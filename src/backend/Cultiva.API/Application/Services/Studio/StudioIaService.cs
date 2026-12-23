using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Domain.Entities.Studio;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Cultiva.API.Infrastructure.ExternalServices.OpenAi;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>IA do Studio: monta prompts com os dados do vídeo, executa e gera título, descrição e capítulos.</summary>
public partial class StudioIaService
{
    /// <summary>Limite de transcrição enviada (cerca de 2 horas de fala), para controlar o custo.</summary>
    private const int MaximoCaracteresTranscricao = 120_000;

    // Regras do YouTube para capítulos
    private const int MinimoCapitulos = 3;
    private const int IntervaloMinimoCapitulos = 10;

    private readonly CultivaDbContext _context;
    private readonly OpenAiClient _ia;
    private readonly StudioConfiguracaoService _config;

    public StudioIaService(CultivaDbContext context, OpenAiClient ia, StudioConfiguracaoService config)
    {
        _context = context;
        _ia = ia;
        _config = config;
    }

    [GeneratedRegex(@"\{\{\s*([a-z_]+)\s*\}\}", RegexOptions.IgnoreCase)]
    private static partial Regex Variavel();

    // ── Prompts das etapas ──────────────────────────────────────────────────

    /// <summary>Troca as variáveis pelos dados do vídeo, para o usuário colar em outra IA.</summary>
    public async Task<string> MontarPromptAsync(Guid usuarioId, Guid etapaId, StudioIaPedidoDTO dto, CancellationToken ct)
    {
        var p = await CarregarPorEtapaAsync(usuarioId, etapaId, ct);
        return Montar(p, dto.Texto, dto.Instrucoes);
    }

    /// <summary>Executa o prompt direto. Não grava: o usuário decide se usa a resposta.</summary>
    public async Task<string> ExecutarAsync(Guid usuarioId, Guid etapaId, StudioIaPedidoDTO dto, CancellationToken ct)
    {
        GarantirConfigurado();
        var p = await CarregarPorEtapaAsync(usuarioId, etapaId, ct);
        var pedido = Montar(p, dto.Texto, dto.Instrucoes);
        var config = await _config.ObterOuCriarAsync(usuarioId);

        var sistema = $"""
            Você ajuda o dono de um canal de YouTube a produzir os vídeos dele.
            Responda em português do Brasil, direto ao ponto, em texto simples pronto para copiar.
            Não faça perguntas no fim nem ofereça ajuda extra.

            Estilo do canal:
            {config.InstrucoesCanal ?? StudioConfiguracaoService.InstrucoesPadrao}
            """;
        return await _ia.GerarTextoAsync(sistema, pedido, ct, dto.BuscarWeb);
    }

    private static string Montar(StudioProducao p, string? texto, string? instrucoes)
    {
        if (string.IsNullOrWhiteSpace(texto))
            throw new ArgumentException("Escreva ou escolha um prompt.");

        var usouInstrucoes = false;
        var montado = Variavel().Replace(texto.Trim(), m =>
        {
            var nome = m.Groups[1].Value.ToLowerInvariant();
            if (nome == "instrucoes") usouInstrucoes = true;
            var valor = nome switch
            {
                "titulo" => p.Titulo,
                "local" => p.Local,
                "ideia" => Conteudo(p, StudioEtapaTipo.Ideia),
                "roteiro" => Conteudo(p, StudioEtapaTipo.Roteiro),
                "conceito_thumb" => Conteudo(p, StudioEtapaTipo.ThumbConceito),
                "titulo_final" => p.YtTitulo ?? p.Titulo,
                "descricao" => p.YtDescricao,
                "instrucoes" => instrucoes,
                "transcricao" => TranscricaoObrigatoria(p),
                _ => m.Value // variável desconhecida fica como foi escrita
            };
            return string.IsNullOrWhiteSpace(valor) ? "(não informado)" : valor.Trim();
        });

        if (!usouInstrucoes && !string.IsNullOrWhiteSpace(instrucoes))
            montado += $"\n\nInstruções adicionais:\n{instrucoes.Trim()}";
        return montado;
    }

    private static string? Conteudo(StudioProducao p, StudioEtapaTipo tipo) =>
        p.Etapas.FirstOrDefault(e => e.Tipo == tipo)?.Conteudo;

    private static string TranscricaoObrigatoria(StudioProducao p) =>
        Transcricao(p) ?? throw new InvalidOperationException("Este prompt usa a transcrição. Faça antes a etapa \"Transcrição do áudio\".");

    /// <summary>Uma linha por frase: "[02:15] texto".</summary>
    private static string? Transcricao(StudioProducao p)
    {
        var segmentos = StudioTranscricaoService.LerSegmentos(p.Transcricao?.SegmentosJson);
        if (segmentos.Count == 0) return null;
        var sb = new StringBuilder();
        foreach (var s in segmentos)
        {
            if (sb.Length > MaximoCaracteresTranscricao)
            {
                sb.AppendLine("[transcrição cortada por tamanho]");
                break;
            }
            sb.AppendLine($"[{Tempo((int)s.I)}] {s.T}");
        }
        return sb.ToString().TrimEnd();
    }

    // ── Título, descrição e capítulos ───────────────────────────────────────

    public async Task<StudioMetadadosPropostaDTO> GerarMetadadosAsync(Guid usuarioId, Guid producaoId, StudioMetadadosGerarDTO dto, CancellationToken ct)
    {
        GarantirConfigurado();
        var p = await Consulta().FirstOrDefaultAsync(x => x.Id == producaoId && x.UsuarioId == usuarioId, ct)
            ?? throw new ArgumentException($"Vídeo com ID {producaoId} não encontrado.");
        var config = await _config.ObterOuCriarAsync(usuarioId);
        var transcricao = Transcricao(p);
        var prompt = StudioConfiguracaoService.Limpar(dto.Prompt) ?? config.PromptMetadados;
        var pedidoExtra = prompt is null ? null : Montar(p, prompt, null);

        var sistema = $"""
            Você escreve os textos de publicação de um canal brasileiro de YouTube.

            - titulos: 5 opções diferentes entre si, cada uma com até 70 caracteres (nunca mais de 100). Fiéis ao vídeo, sem caça-clique falso.
            - descricao: de 2 a 4 parágrafos curtos. As duas primeiras frases precisam funcionar sozinhas na busca.
              Não inclua capítulos, hashtags, links nem redes sociais: eles entram depois.
            - capitulos: de 4 a 12, cobrindo o vídeo inteiro. Copie o tempo da linha da transcrição em que o assunto começa.
              O primeiro é 00:00. Títulos com até 40 caracteres. Sem transcrição, devolva lista vazia.
            - tags: de 10 a 15 termos de busca, sem "#".
            - hashtags: de 3 a 5, com "#" e sem espaços.
            - comentarioFixado: um comentário curto que convide a responder.

            A transcrição é automática: corrija nomes próprios com ajuda do nome do vídeo, do local e da ideia.
            Use só informações do material recebido.

            O prompt e as anotações do dono do canal valem mais que o estilo do canal e que as orientações acima sobre tom,
            tamanho e formato dos textos. As anotações são só deste vídeo e valem mais que o prompt.
            Não mudam: 5 títulos de até 100 caracteres, os tempos dos capítulos e não inventar fatos.

            Estilo do canal:
            {config.InstrucoesCanal ?? StudioConfiguracaoService.InstrucoesPadrao}
            """;

        var sb = new StringBuilder();
        sb.AppendLine($"Vídeo: {p.Titulo}");
        Anexar(sb, "Local", p.Local);
        Anexar(sb, "Ideia", Conteudo(p, StudioEtapaTipo.Ideia));
        Anexar(sb, "Conceito da thumb", Conteudo(p, StudioEtapaTipo.ThumbConceito));
        Anexar(sb, "Prompt do dono do canal", pedidoExtra);
        Anexar(sb, "Anotações do dono do canal", dto.Instrucoes);
        // Sem transcrição, o roteiro é o que melhor descreve o vídeo
        if (transcricao is null) Anexar(sb, "Roteiro", Conteudo(p, StudioEtapaTipo.Roteiro));
        else Anexar(sb, "Transcrição", transcricao);

        var json = await _ia.GerarJsonAsync(sistema, [new ConteudoIa.Texto(sb.ToString())], "metadados_video", Schema(), ct);

        var proposta = new StudioMetadadosPropostaDTO
        {
            Titulos = Strings(json, "titulos").Take(5).ToList(),
            Descricao = json.GetProperty("descricao").GetString()?.Trim() ?? "",
            Tags = string.Join(", ", Strings(json, "tags").Select(t => t.TrimStart('#').Replace(",", ""))),
            Hashtags = string.Join(' ', Strings(json, "hashtags").Select(h => "#" + h.Replace("#", "").Replace(" ", ""))),
            ComentarioFixado = json.GetProperty("comentarioFixado").GetString()?.Trim() ?? ""
        };

        if (transcricao is null)
            proposta.Avisos.Add("Sem transcrição não dá para criar os capítulos. Faça a etapa \"Transcrição do áudio\" e gere de novo.");
        else
        {
            var capitulos = AjustarCapitulos(
                json.GetProperty("capitulos").EnumerateArray()
                    .Select(c => (Tempo: c.GetProperty("tempo").GetString(), Titulo: c.GetProperty("titulo").GetString())),
                (int)(p.Transcricao?.DuracaoSeg ?? 0));
            if (capitulos.Count >= MinimoCapitulos)
                proposta.Capitulos = string.Join('\n', capitulos.Select(c => $"{Tempo(c.Seg)} {c.Titulo}"));
            else
                proposta.Avisos.Add("O vídeo é curto demais ou não tem assuntos suficientes para capítulos (o YouTube exige ao menos 3).");
        }
        return proposta;
    }

    /// <summary>Aplica as regras do YouTube: começa em 00:00, em ordem, com pelo menos 10 s cada.</summary>
    public static List<(int Seg, string Titulo)> AjustarCapitulos(IEnumerable<(string? Tempo, string? Titulo)> brutos, int duracaoSeg)
    {
        var lista = new List<(int Seg, string Titulo)>();
        foreach (var (seg, titulo) in brutos
            .Select(b => (Seg: LerTempo(b.Tempo), Titulo: (b.Titulo ?? "").Replace('\n', ' ').Trim()))
            .Where(b => b.Seg is not null && b.Titulo.Length > 0)
            .Select(b => (b.Seg!.Value, b.Titulo))
            .OrderBy(b => b.Value))
        {
            var inicio = lista.Count == 0 ? 0 : seg;
            if (lista.Count > 0 && inicio - lista[^1].Seg < IntervaloMinimoCapitulos) continue;
            if (duracaoSeg > 0 && inicio > 0 && duracaoSeg - inicio < IntervaloMinimoCapitulos) continue;
            lista.Add((inicio, titulo));
        }
        return lista;
    }

    private static int? LerTempo(string? texto)
    {
        var partes = (texto ?? "").Trim().Trim('[', ']').Split(':');
        if (partes.Length is < 2 or > 3) return null;
        var total = 0;
        foreach (var parte in partes)
        {
            if (!int.TryParse(parte, NumberStyles.None, CultureInfo.InvariantCulture, out var n)) return null;
            total = total * 60 + n;
        }
        return total;
    }

    private static string Tempo(int seg) =>
        seg >= 3600 ? $"{seg / 3600}:{seg / 60 % 60:00}:{seg % 60:00}" : $"{seg / 60:00}:{seg % 60:00}";

    // ── Apoio ───────────────────────────────────────────────────────────────

    private void GarantirConfigurado()
    {
        if (!_ia.Configurado)
            throw new InvalidOperationException("A integração com IA não está configurada no servidor (OpenAI:ApiKey).");
    }

    private IQueryable<StudioProducao> Consulta() =>
        _context.StudioProducoes.AsNoTracking().AsSplitQuery().Include(x => x.Etapas).Include(x => x.Transcricao);

    private async Task<StudioProducao> CarregarPorEtapaAsync(Guid usuarioId, Guid etapaId, CancellationToken ct) =>
        await Consulta().FirstOrDefaultAsync(x => x.UsuarioId == usuarioId && x.Etapas.Any(e => e.Id == etapaId), ct)
        ?? throw new ArgumentException($"Etapa com ID {etapaId} não encontrada.");

    private static void Anexar(StringBuilder sb, string nome, string? texto)
    {
        if (!string.IsNullOrWhiteSpace(texto)) sb.AppendLine($"\n{nome}:\n{texto.Trim()}");
    }

    private static IEnumerable<string> Strings(JsonElement json, string nome) =>
        json.GetProperty(nome).EnumerateArray().Select(e => (e.GetString() ?? "").Trim()).Where(s => s.Length > 0);

    private static JsonObject Schema() => (JsonObject)JsonNode.Parse("""
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["titulos", "descricao", "capitulos", "tags", "hashtags", "comentarioFixado"],
          "properties": {
            "titulos": { "type": "array", "items": { "type": "string" } },
            "descricao": { "type": "string" },
            "capitulos": {
              "type": "array",
              "items": {
                "type": "object",
                "additionalProperties": false,
                "required": ["tempo", "titulo"],
                "properties": {
                  "tempo": { "type": "string", "description": "mm:ss ou h:mm:ss, igual ao da transcrição" },
                  "titulo": { "type": "string" }
                }
              }
            },
            "tags": { "type": "array", "items": { "type": "string" } },
            "hashtags": { "type": "array", "items": { "type": "string" } },
            "comentarioFixado": { "type": "string" }
          }
        }
        """)!;
}
