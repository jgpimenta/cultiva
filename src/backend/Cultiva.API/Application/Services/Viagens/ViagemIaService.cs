using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cultiva.API.Application.DTOs.Viagens;
using Cultiva.API.Domain.Entities.Viagens;
using Cultiva.API.Infrastructure.Data.Context;
using Cultiva.API.Infrastructure.ExternalServices.Importacao;
using Cultiva.API.Infrastructure.ExternalServices.OpenAi;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Viagens;

/// <summary>
/// Recursos de IA da Gestão de Viagens:
/// 1) Importar item: lê PDF/imagem/link e devolve RASCUNHOS (nada é gravado aqui).
/// 2) Como chegar: instruções de transporte público, só para item comprado (economiza tokens).
/// </summary>
public class ViagemIaService
{
    public const long TamanhoMaximoArquivo = 15 * 1024 * 1024;

    private static readonly HashSet<string> TiposAceitos =
        ["application/pdf", "image/jpeg", "image/png", "image/webp", "image/gif"];

    private readonly CultivaDbContext _context;
    private readonly OpenAiClient _ia;
    private readonly LeitorDeLink _leitor;
    private readonly ViagemService _viagens;
    private readonly ILogger<ViagemIaService> _logger;

    public ViagemIaService(
        CultivaDbContext context,
        OpenAiClient ia,
        LeitorDeLink leitor,
        ViagemService viagens,
        ILogger<ViagemIaService> logger)
    {
        _context = context;
        _ia = ia;
        _leitor = leitor;
        _viagens = viagens;
        _logger = logger;
    }

    // =========================================================================
    // IMPORTAÇÃO
    // =========================================================================

    public async Task<ImportacaoResultadoDTO> ImportarAsync(
        Guid usuarioId, Guid projetoId, IFormFile? arquivo, string? link, CancellationToken ct = default)
    {
        var projeto = await _context.ViagensProjeto.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projetoId && p.UsuarioId == usuarioId, ct)
            ?? throw new ArgumentException($"Viagem com ID {projetoId} não encontrada.");

        link = string.IsNullOrWhiteSpace(link) ? null : link.Trim();
        if (arquivo is null && link is null)
            throw new ArgumentException("Envie um arquivo (PDF ou imagem) ou informe um link.");

        if (!_ia.Configurado)
            throw new InvalidOperationException(
                "A integração com IA não está configurada no servidor (OpenAI:ApiKey).");

        var resultado = new ImportacaoResultadoDTO();
        var conteudo = new List<ConteudoIa>();

        // ---- 1. Obtém o conteúdo ----
        if (arquivo is not null)
        {
            var (bytes, tipo) = await LerArquivoAsync(arquivo, ct);
            conteudo.Add(new ConteudoIa.Arquivo(arquivo.FileName, tipo, bytes));
            resultado.Fonte = arquivo.FileName;
        }

        if (link is not null)
        {
            resultado.Fonte = resultado.Fonte.Length > 0 ? $"{resultado.Fonte} + {link}" : link;
            switch (await _leitor.LerAsync(link, ct))
            {
                case ConteudoDoLink.Arquivo a:
                    conteudo.Add(new ConteudoIa.Arquivo(a.NomeArquivo, a.ContentType, a.Bytes));
                    conteudo.Add(new ConteudoIa.Texto($"Arquivo baixado do link: {a.Url}"));
                    break;
                case ConteudoDoLink.Pagina p:
                    conteudo.Add(new ConteudoIa.Texto($"Conteúdo da página do link:\n{p.Texto}"));
                    break;
                case ConteudoDoLink.SoUrl s:
                    conteudo.Add(new ConteudoIa.Texto(
                        $"Não foi possível ler a página ({s.Motivo}). Use só o que a própria URL informa " +
                        $"(nome no caminho, parâmetros como checkin/checkout/adultos): {s.Url}"));
                    resultado.Avisos.Add(
                        $"Não deu para ler o site ({s.Motivo}); os dados vieram só do endereço do link. Confira com atenção.");
                    break;
            }
        }

        // ---- 2. Contexto: catálogos e roteiro ----
        var categorias = await _context.ViagemCategorias.AsNoTracking().Where(c => c.Ativo).OrderBy(c => c.Ordem).ToListAsync(ct);
        var tipos = await _context.TiposTransporte.AsNoTracking().Where(t => t.Ativo).OrderBy(t => t.Id).ToListAsync(ct);
        var moedas = await _context.Moedas.AsNoTracking().Where(m => m.Ativo).ToListAsync(ct);
        var cidades = await _context.ViagensCidade.AsNoTracking()
            .Where(c => c.ViagemProjetoId == projetoId)
            .OrderBy(c => c.Ordem).ThenBy(c => c.DataInicio)
            .ToListAsync(ct);

        conteudo.Insert(0, new ConteudoIa.Texto(MontarContexto(projeto, categorias, tipos, moedas, cidades)));

        // ---- 3. IA ----
        var json = await _ia.GerarJsonAsync(InstrucoesImportacao, conteudo, "itens_viagem", SchemaImportacao(), ct);

        // ---- 4. Valida e converte para o formato da tela ----
        if (json.TryGetProperty("avisosGerais", out var gerais))
            resultado.Avisos.AddRange(gerais.EnumerateArray().Select(a => a.GetString()).OfType<string>().Where(a => a.Length > 0));

        foreach (var bruto in json.GetProperty("itens").EnumerateArray())
            resultado.Itens.Add(MapearItem(bruto, link, categorias, tipos, moedas, cidades));

        if (resultado.Itens.Count == 0)
            resultado.Avisos.Add("Nenhum item de viagem foi encontrado neste conteúdo.");

        _logger.LogInformation("Importação com IA: {Qtd} item(ns) de {Fonte}", resultado.Itens.Count, resultado.Fonte);
        return resultado;
    }

    private static async Task<(byte[] Bytes, string Tipo)> LerArquivoAsync(IFormFile arquivo, CancellationToken ct)
    {
        if (arquivo.Length == 0)
            throw new ArgumentException("O arquivo está vazio.");
        if (arquivo.Length > TamanhoMaximoArquivo)
            throw new ArgumentException("O arquivo passa de 15 MB.");

        using var ms = new MemoryStream();
        await arquivo.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();

        // Confia nos bytes, não na extensão
        var tipo = LeitorDeLink.TipoPorAssinatura(bytes);
        if (tipo is null || !TiposAceitos.Contains(tipo))
            throw new ArgumentException(
                "Formato não suportado. Envie PDF, JPG, PNG, WEBP ou GIF (fotos HEIC do iPhone: exporte como JPG).");

        return (bytes, tipo);
    }

    private const string InstrucoesImportacao = """
        Você extrai dados de reservas e compras de viagem (passagens, hospedagens, passeios, seguros, aluguel de carro)
        para o planejador de viagens Cultiva. Responda SOMENTE no JSON do schema.

        Regras:
        - Crie um item por coisa comprável. Voo/trem com conexões no mesmo sentido = 1 item (origem inicial, destino final,
          saída do primeiro trecho, chegada do último; conexões e números de voo nas observações).
        - Ida e volta no mesmo bilhete = 2 itens (ida e volta). Se houver um só preço, coloque o total no item de ida,
          0 no de volta, e explique nas observações dos dois.
        - descricao: curta e útil, ex.: "Voo LATAM GRU → LIS (LA8084)", "Hotel Avenida Palace – 3 noites",
          "Trem Lisboa → Porto (Alfa Pendular)". Máximo 120 caracteres.
        - valor: total pago pelo item com taxas, na moeda mostrada. moedaCodigo: código ISO (EUR, USD, BRL...).
          Se não houver preço, valor = null.
        - categoriaId e tipoTransporteId: use SOMENTE ids das listas do contexto. Se nenhum servir, null.
        - tipoDetalhe: "transporte" para deslocamento entre cidades, "hospedagem" para hotel/apartamento, senão "nenhum".
          Preencha só o bloco correspondente; os campos do outro bloco ficam null.
        - Datas e horas: hora LOCAL do lugar, formato yyyy-MM-ddTHH:mm. Se só houver a data, use 15:00 para check-in,
          11:00 para check-out e 00:00 para transporte, e avise. Datas de cidade: yyyy-MM-dd.
        - Ano ausente: deduza pelo período da viagem do contexto.
        - origem/destino de transporte: "Cidade (aeroporto/estação)", ex.: "Lisboa (LIS)", "Porto (Campanhã)".
        - cidade: a cidade a que o item pertence (transporte: a cidade de DESTINO; hospedagem: a cidade do hotel;
          passeio: onde acontece). Se ela já estiver no roteiro do contexto, preencha cidadeExistenteId com o id e deixe
          os outros campos de cidade null, exceto endereco para hospedagem. Se não estiver, cidadeExistenteId = null e preencha cidade e pais
          (nomes em português), dataChegada (chegada do transporte ou check-in) e dataSaida (check-out; null se não souber).
          endereco: endereço completo da hospedagem, se for hospedagem. Item sem cidade definida (ex.: seguro): tudo null.
          Voo/trem de volta para casa (último trecho, retorno à cidade onde a viagem começou): cidade tudo null.
        - observacoes: localizador/código da reserva, números de voo, bagagem incluída, regra de cancelamento.
          Curto (até 400 caracteres). NUNCA copie número de documento, de cartão ou dados de pagamento.
        - Não invente. Campo que não aparece = null, e diga em avisos do item o que faltou ou ficou duvidoso.
        - avisosGerais: problemas do documento como um todo (ilegível, não é uma reserva etc.). Escreva em português.
        """;

    private static string MontarContexto(
        ViagemProjeto projeto,
        List<ViagemCategoria> categorias,
        List<TipoTransporte> tipos,
        List<Moeda> moedas,
        List<ViagemCidade> cidades)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Hoje: {DateTime.Today:yyyy-MM-dd}");
        sb.AppendLine($"Viagem: {projeto.Nome}; período: {projeto.DataInicio:yyyy-MM-dd} a {projeto.DataFim:yyyy-MM-dd}");
        sb.AppendLine("Categorias (id: nome): " + string.Join("; ", categorias.Select(c => $"{c.Id}: {c.Nome}")));
        sb.AppendLine("Tipos de transporte (id: nome): " + string.Join("; ", tipos.Select(t => $"{t.Id}: {t.Nome}")));
        sb.AppendLine("Moedas cadastradas: " + string.Join(", ", moedas.Select(m => m.Codigo)));
        sb.AppendLine(cidades.Count == 0 ? "Roteiro: (vazio)" : "Roteiro (id | cidade | país | chegada a saída):");
        foreach (var c in cidades)
            sb.AppendLine($"- {c.Id} | {c.Cidade} | {c.Pais} | {c.DataInicio:yyyy-MM-dd} a {c.DataFim:yyyy-MM-dd}");
        return sb.ToString();
    }

    /// <summary>Schema estrito (structured outputs): todos os campos obrigatórios, nulos permitidos.</summary>
    private static JsonObject SchemaImportacao() => (JsonObject)JsonNode.Parse("""
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["itens", "avisosGerais"],
          "properties": {
            "avisosGerais": { "type": "array", "items": { "type": "string" } },
            "itens": {
              "type": "array",
              "items": {
                "type": "object",
                "additionalProperties": false,
                "required": ["categoriaId", "descricao", "valor", "moedaCodigo", "observacoes", "tipoDetalhe",
                             "transporte", "hospedagem", "cidade", "avisos"],
                "properties": {
                  "categoriaId": { "type": ["integer", "null"] },
                  "descricao": { "type": "string" },
                  "valor": { "type": ["number", "null"] },
                  "moedaCodigo": { "type": ["string", "null"] },
                  "observacoes": { "type": ["string", "null"] },
                  "tipoDetalhe": { "type": "string", "enum": ["nenhum", "transporte", "hospedagem"] },
                  "transporte": {
                    "type": "object",
                    "additionalProperties": false,
                    "required": ["tipoTransporteId", "origem", "destino", "dataHoraSaida", "dataHoraChegada", "tempoViagemMinutos"],
                    "properties": {
                      "tipoTransporteId": { "type": ["integer", "null"] },
                      "origem": { "type": ["string", "null"] },
                      "destino": { "type": ["string", "null"] },
                      "dataHoraSaida": { "type": ["string", "null"] },
                      "dataHoraChegada": { "type": ["string", "null"] },
                      "tempoViagemMinutos": { "type": ["integer", "null"] }
                    }
                  },
                  "hospedagem": {
                    "type": "object",
                    "additionalProperties": false,
                    "required": ["nomeLocal", "endereco", "checkIn", "checkOut"],
                    "properties": {
                      "nomeLocal": { "type": ["string", "null"] },
                      "endereco": { "type": ["string", "null"] },
                      "checkIn": { "type": ["string", "null"] },
                      "checkOut": { "type": ["string", "null"] }
                    }
                  },
                  "cidade": {
                    "type": "object",
                    "additionalProperties": false,
                    "required": ["cidadeExistenteId", "cidade", "pais", "dataChegada", "dataSaida", "endereco"],
                    "properties": {
                      "cidadeExistenteId": { "type": ["string", "null"] },
                      "cidade": { "type": ["string", "null"] },
                      "pais": { "type": ["string", "null"] },
                      "dataChegada": { "type": ["string", "null"] },
                      "dataSaida": { "type": ["string", "null"] },
                      "endereco": { "type": ["string", "null"] }
                    }
                  },
                  "avisos": { "type": "array", "items": { "type": "string" } }
                }
              }
            }
          }
        }
        """)!;

    private static ItemImportadoDTO MapearItem(
        JsonElement j,
        string? link,
        List<ViagemCategoria> categorias,
        List<TipoTransporte> tipos,
        List<Moeda> moedas,
        List<ViagemCidade> cidades)
    {
        var item = new ItemImportadoDTO
        {
            Descricao = Cortar(Texto(j, "descricao"), 300) ?? "Item importado",
            Observacoes = Cortar(Texto(j, "observacoes"), 1000),
            Link = link,
            Avisos = j.GetProperty("avisos").EnumerateArray().Select(a => a.GetString()).OfType<string>().ToList()
        };

        // Categoria
        var categoriaId = Inteiro(j, "categoriaId");
        if (categoriaId is { } cid && categorias.Any(c => c.Id == cid))
            item.ViagemCategoriaId = cid;
        else
            item.Avisos.Add("Escolha a categoria.");

        // Valor e moeda
        var valor = Decimal(j, "valor");
        if (valor is { } v && v >= 0)
            item.ValorOriginal = Math.Round(v, 2);
        else
            item.Avisos.Add("Valor não encontrado: informe manualmente.");

        var codigo = Texto(j, "moedaCodigo")?.ToUpperInvariant();
        if (codigo is not null)
        {
            var moeda = moedas.FirstOrDefault(m => m.Codigo == codigo);
            if (moeda is not null) item.MoedaId = moeda.Id;
            else item.Avisos.Add($"A moeda {codigo} não está cadastrada no sistema.");
        }

        // Detalhes
        item.TipoDetalhe = Texto(j, "tipoDetalhe") is "transporte" or "hospedagem" ? Texto(j, "tipoDetalhe")! : "nenhum";

        if (item.TipoDetalhe == "transporte")
        {
            var t = j.GetProperty("transporte");
            var tipoId = Inteiro(t, "tipoTransporteId");
            item.Transporte = new TransporteImportadoDTO
            {
                TipoTransporteId = tipoId is { } tid && tipos.Any(x => x.Id == tid) ? tid : null,
                Origem = Cortar(Texto(t, "origem"), 150),
                Destino = Cortar(Texto(t, "destino"), 150),
                DataHoraSaida = DataHora(Texto(t, "dataHoraSaida")),
                DataHoraChegada = DataHora(Texto(t, "dataHoraChegada")),
                TempoViagemMinutos = Inteiro(t, "tempoViagemMinutos") is > 0 and var min ? min : null
            };

            if (item.Transporte.TipoTransporteId is null)
                item.Avisos.Add("Escolha o tipo de transporte.");
        }
        else if (item.TipoDetalhe == "hospedagem")
        {
            var h = j.GetProperty("hospedagem");
            item.Hospedagem = new HospedagemImportadaDTO
            {
                NomeLocal = Cortar(Texto(h, "nomeLocal"), 200),
                Endereco = Cortar(Texto(h, "endereco"), 400),
                LinkReserva = link,
                CheckIn = DataHora(Texto(h, "checkIn")),
                CheckOut = DataHora(Texto(h, "checkOut"))
            };
        }

        // Cidade: existente (pelo id ou pelo nome) ou sugestão de nova
        var c = j.GetProperty("cidade");
        var nomeCidade = Texto(c, "cidade");
        var endereco = Cortar(Texto(c, "endereco") ?? item.Hospedagem?.Endereco, 400);

        var existente =
            (Guid.TryParse(Texto(c, "cidadeExistenteId"), out var gid) ? cidades.FirstOrDefault(x => x.Id == gid) : null)
            ?? (nomeCidade is null ? null : cidades.FirstOrDefault(x => MesmoNome(x.Cidade, nomeCidade)));

        if (existente is not null)
        {
            item.ViagemCidadeId = existente.Id;
            if (item.TipoDetalhe == "hospedagem" && endereco is not null && string.IsNullOrWhiteSpace(existente.Endereco))
                item.EnderecoParaCidade = endereco;
        }
        else if (nomeCidade is not null)
        {
            var inicio = Data(Texto(c, "dataChegada"));
            item.CidadeSugerida = new CidadeSugeridaDTO
            {
                Cidade = Cortar(nomeCidade, 150)!,
                Pais = Cortar(Texto(c, "pais"), 100) ?? string.Empty,
                DataInicio = inicio,
                DataFim = Data(Texto(c, "dataSaida")),
                Endereco = item.TipoDetalhe == "hospedagem" ? endereco : null,
                // Posição pela data de chegada; sem data, vai para o fim
                Ordem = inicio is { } d
                    ? cidades.Count(x => x.DataInicio <= d) + 1
                    : (cidades.Count == 0 ? 1 : cidades.Max(x => x.Ordem) + 1)
            };
        }

        return item;
    }

    // =========================================================================
    // COMO CHEGAR (transporte público) — só depois da compra
    // =========================================================================

    public async Task<ViagemItemResponseDTO> GerarComoChegarAsync(
        Guid usuarioId, Guid itemId, bool regerar, CancellationToken ct = default)
    {
        var item = await _context.ViagemItens
            .Include(i => i.Projeto)
            .Include(i => i.Transporte).ThenInclude(t => t!.Tipo)
            .Include(i => i.Cidade)
            .FirstOrDefaultAsync(i => i.Id == itemId, ct);

        if (item is null || item.Projeto.UsuarioId != usuarioId)
            throw new ArgumentException($"Item com ID {itemId} não encontrado.");

        // Já gerado: devolve o que está salvo, sem gastar tokens
        if (!regerar && !string.IsNullOrWhiteSpace(item.ComoChegar))
            return await _viagens.ObterItemAsync(usuarioId, itemId);

        if (!item.Comprado)
            throw new InvalidOperationException("O \"como chegar\" é gerado só depois de marcar o item como comprado.");

        var t = item.Transporte;
        if (t is null || string.IsNullOrWhiteSpace(t.Origem) || string.IsNullOrWhiteSpace(t.Destino))
            throw new InvalidOperationException("O \"como chegar\" vale para itens de transporte com origem e destino.");

        var cidades = await _context.ViagensCidade.AsNoTracking()
            .Where(c => c.ViagemProjetoId == item.ViagemProjetoId)
            .ToListAsync(ct);

        var cidadeDestino = item.Cidade ?? cidades.FirstOrDefault(c => Contem(t.Destino, c.Cidade));
        var cidadeOrigem = cidades.FirstOrDefault(c => c.Id != cidadeDestino?.Id && Contem(t.Origem, c.Cidade));

        var trechos = new List<string>();
        if (!string.IsNullOrWhiteSpace(cidadeOrigem?.Endereco))
            trechos.Add(
                $"IDA AO EMBARQUE: sair de \"{cidadeOrigem.Endereco}\" ({cidadeOrigem.Cidade}, {cidadeOrigem.Pais}) " +
                $"até \"{t.Origem}\". Saída do {t.Tipo?.Nome?.ToLowerInvariant() ?? "transporte"}: {Hora(t.DataHoraSaida)}.");
        if (!string.IsNullOrWhiteSpace(cidadeDestino?.Endereco))
            trechos.Add(
                $"CHEGADA: do desembarque em \"{t.Destino}\" até \"{cidadeDestino.Endereco}\" " +
                $"({cidadeDestino.Cidade}, {cidadeDestino.Pais}). Chegada prevista: {Hora(t.DataHoraChegada)}.");

        if (trechos.Count == 0)
            throw new InvalidOperationException(
                $"Cadastre, na aba Roteiro, o endereço onde vai ficar em {cidadeDestino?.Cidade ?? t.Destino} " +
                "para gerar o \"como chegar\".");

        var pergunta = $"Item: {item.Descricao} ({t.Origem} → {t.Destino}).\n\n" + string.Join("\n\n", trechos);

        item.ComoChegar = await _ia.GerarTextoAsync(InstrucoesComoChegar, pergunta, ct);
        item.ComoChegarGeradoEm = DateTimeOffset.UtcNow;
        item.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Como chegar gerado para o item {ItemId}", itemId);
        return await _viagens.ObterItemAsync(usuarioId, itemId);
    }

    private const string InstrucoesComoChegar = """
        Você é um assistente de viagem para brasileiros. Para cada trecho informado, explique como fazer o percurso
        de TRANSPORTE PÚBLICO (metrô, trem, ônibus, bonde/VLT, ônibus do aeroporto), com:
        linhas e estações (onde embarcar, baldeações, onde descer), tempo estimado, preço aproximado na moeda local
        e onde/como comprar o bilhete (app, máquina, cartão por aproximação). Considere o horário: se for de madrugada
        ou tarde da noite, diga se o transporte público funciona. No fim de cada trecho, dê a alternativa de táxi/app
        com preço aproximado. Pesquise informações atuais quando possível.
        Responda em português do Brasil, em TEXTO SIMPLES (sem markdown: sem #, *, negrito ou tabelas), com um título
        em maiúsculas por trecho e passos numerados. Seja objetivo (até ~200 palavras por trecho).
        Termine com: "Confira horários e preços antes de viajar."
        """;

    // =========================================================================
    // AUXILIARES
    // =========================================================================

    private static string Hora(DateTimeOffset? d) =>
        d is null ? "não informada" : d.Value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    private static string? Texto(JsonElement e, string prop) =>
        e.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString())
            ? v.GetString()!.Trim()
            : null;

    private static int? Inteiro(JsonElement e, string prop) =>
        e.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;

    private static decimal? Decimal(JsonElement e, string prop) =>
        e.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var n) ? n : null;

    private static string? Cortar(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];

    /// <summary>Normaliza para "yyyy-MM-ddTHH:mm" (formato do input datetime-local); inválido = null.</summary>
    private static string? DataHora(string? s)
    {
        if (s is null) return null;
        string[] formatos = ["yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd"];
        return DateTime.TryParseExact(s, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture)
            : null;
    }

    private static DateOnly? Data(string? s) =>
        s is not null && DateOnly.TryParseExact(s.Length >= 10 ? s[..10] : s, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    private static string Normalizar(string s)
    {
        var decomposto = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposto.Length);
        foreach (var ch in decomposto)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(ch));
        return sb.ToString().Trim();
    }

    private static bool MesmoNome(string a, string b) => Normalizar(a) == Normalizar(b);

    /// <summary>"Lisboa (LIS)" contém "Lisboa"; ignora acentos e maiúsculas.</summary>
    private static bool Contem(string texto, string cidade) =>
        !string.IsNullOrWhiteSpace(cidade) && Normalizar(texto).Contains(Normalizar(cidade));
}
