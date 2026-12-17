using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Domain.Entities.Studio;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Cultiva.API.Infrastructure.ExternalServices.OpenAi;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>IA do Studio: roteiro (gerar e revisar) e sugestão de shorts. Nada é gravado aqui.</summary>
public class StudioIaService
{
    private static readonly string[] TodosOsBlocos = ["hook", "desenvolvimento", "cta", "finalizacao", "cenas"];

    /// <summary>Limite de texto da transcrição enviado para sugerir shorts (controla o custo).</summary>
    private const int MaximoCaracteresTranscricao = 60_000;

    private readonly CultivaDbContext _context;
    private readonly OpenAiClient _ia;
    private readonly StudioConfiguracaoService _config;
    private readonly ILogger<StudioIaService> _logger;

    public StudioIaService(CultivaDbContext context, OpenAiClient ia, StudioConfiguracaoService config, ILogger<StudioIaService> logger)
    {
        _context = context;
        _ia = ia;
        _config = config;
        _logger = logger;
    }

    // ── Roteiro ─────────────────────────────────────────────────────────────

    public async Task<StudioRoteiroPropostaDTO> GerarRoteiroAsync(Guid usuarioId, Guid videoId, StudioRoteiroGerarDTO dto, CancellationToken ct)
    {
        GarantirConfigurado();
        var (video, ideia) = await CarregarAsync(usuarioId, videoId, ct);
        var config = await _config.ObterOuCriarAsync(usuarioId);

        var blocos = (dto.Blocos is { Count: > 0 } ? dto.Blocos : TodosOsBlocos.ToList())
            .Select(b => b.Trim().ToLowerInvariant())
            .Where(TodosOsBlocos.Contains)
            .ToHashSet();
        if (blocos.Count == 0)
            throw new ArgumentException("Escolha ao menos um bloco para gerar.");

        var curto = video.Tipo == StudioVideoTipo.Short;
        var instrucoes = $"""
            Você é roteirista de um canal brasileiro de YouTube sobre lugares, história e curiosidades.
            Escreva roteiros para serem FALADOS em voz alta pelo apresentador durante a gravação no local.

            Formato: {(curto ? "SHORT/REEL vertical de 20 a 60 segundos" : "vídeo longo de YouTube (8 a 20 minutos)")}.
            - Hook: {(curto ? "até 3 segundos de fala, algo que faça a pessoa parar de rolar a tela" : "os primeiros 30 segundos; precisa prender a atenção")}. Dê exatamente 3 opções diferentes entre si.
            - Desenvolvimento: tópicos curtos, um por linha começando com "- ", na ordem em que serão gravados. {(curto ? "No máximo 4 tópicos." : "De 6 a 12 tópicos.")}
            - CTA: exatamente 3 opções, naturais e engraçadas, cada uma com o momento sugerido para entrar.
            - Finalização: 1 ou 2 opções.
            - Cenas: lista do que gravar (falas e B-rolls), cada uma ligada a um bloco (hook, desenvolvimento, cta, finalizacao).

            Gere SOMENTE estes blocos: {string.Join(", ", blocos)}. Para os outros devolva lista vazia ou texto vazio.
            Se o usuário já escreveu algo num bloco, respeite as ideias dele e complete ou melhore, sem mudar o sentido.
            Não invente fatos históricos específicos (datas, nomes) que não estejam nas informações; quando precisar, escreva [CONFERIR: ...].

            Instruções fixas do canal:
            {config.InstrucoesCanal ?? StudioConfiguracaoService.InstrucoesPadrao}
            """;

        var sb = new StringBuilder();
        sb.AppendLine($"Ideia: {ideia.Titulo}");
        if (ideia.Local is not null) sb.AppendLine($"Local: {ideia.Local}");
        if (ideia.Descricao is not null) sb.AppendLine($"Descrição: {ideia.Descricao}");
        if (ideia.Notas is not null) sb.AppendLine($"Notas: {ideia.Notas}");
        if (ideia.Tags is not null) sb.AppendLine($"Tags: {ideia.Tags}");
        sb.AppendLine($"Título de trabalho do vídeo: {video.Titulo}");
        AnexarBloco(sb, "Hook atual", dto.RoteiroHook);
        AnexarBloco(sb, "Desenvolvimento atual", dto.RoteiroDesenvolvimento);
        AnexarBloco(sb, "CTA atual", dto.RoteiroCta);
        AnexarBloco(sb, "Finalização atual", dto.RoteiroFinalizacao);
        if (!string.IsNullOrWhiteSpace(dto.Instrucoes)) sb.AppendLine($"\nPedido do apresentador agora: {dto.Instrucoes.Trim()}");

        var json = await _ia.GerarJsonAsync(instrucoes, [new ConteudoIa.Texto(sb.ToString())], "roteiro_video", SchemaRoteiro(), ct);

        var proposta = new StudioRoteiroPropostaDTO
        {
            Hooks = Strings(json, "hooks"),
            Desenvolvimento = Texto(json, "desenvolvimento"),
            Finalizacoes = Strings(json, "finalizacoes"),
            Ctas = json.GetProperty("ctas").EnumerateArray()
                .Select(c => new StudioCtaSugestaoDTO { Texto = c.GetProperty("texto").GetString() ?? "", Momento = c.GetProperty("momento").GetString() ?? "" })
                .Where(c => c.Texto.Length > 0).ToList(),
            Cenas = json.GetProperty("cenas").EnumerateArray()
                .Select(c => new StudioCenaDTO { Bloco = c.GetProperty("bloco").GetString() ?? "", Cena = c.GetProperty("cena").GetString() ?? "" })
                .Where(c => c.Cena.Length > 0).ToList()
        };

        // Guarda o pedido para a próxima vez (não mexe nos blocos)
        var entidade = await _context.StudioVideos.FirstAsync(v => v.Id == videoId, ct);
        entidade.RoteiroInstrucoes = StudioIdeiaService.Limpar(dto.Instrucoes);
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Roteiro gerado por IA para o vídeo {VideoId} (blocos: {Blocos})", videoId, string.Join(",", blocos));
        return proposta;
    }

    public async Task<StudioRoteiroRevisaoDTO> RevisarRoteiroAsync(Guid usuarioId, Guid videoId, StudioRoteiroGerarDTO dto, CancellationToken ct)
    {
        GarantirConfigurado();
        var (video, ideia) = await CarregarAsync(usuarioId, videoId, ct);
        var config = await _config.ObterOuCriarAsync(usuarioId);

        if (string.IsNullOrWhiteSpace(dto.RoteiroHook) && string.IsNullOrWhiteSpace(dto.RoteiroDesenvolvimento)
            && string.IsNullOrWhiteSpace(dto.RoteiroCta) && string.IsNullOrWhiteSpace(dto.RoteiroFinalizacao))
            throw new ArgumentException("Escreva algum bloco do roteiro antes de pedir a revisão.");

        var instrucoes = $"""
            Você revisa roteiros falados de um canal brasileiro de YouTube sobre lugares e história.
            Formato: {(video.Tipo == StudioVideoTipo.Short ? "short/reel vertical" : "vídeo longo")}.
            Faça de 2 a 6 comentários objetivos (ritmo, força do hook, naturalidade do CTA, fechamento).
            Para cada bloco, devolva uma versão revisada SÓ se houver melhoria real; caso contrário devolva null.
            Mantenha a voz e as ideias do autor; não reescreva tudo. Não invente fatos.

            Instruções fixas do canal:
            {config.InstrucoesCanal ?? StudioConfiguracaoService.InstrucoesPadrao}
            """;

        var sb = new StringBuilder();
        sb.AppendLine($"Ideia: {ideia.Titulo}{(ideia.Local is null ? "" : $" ({ideia.Local})")}");
        AnexarBloco(sb, "Hook", dto.RoteiroHook);
        AnexarBloco(sb, "Desenvolvimento", dto.RoteiroDesenvolvimento);
        AnexarBloco(sb, "CTA", dto.RoteiroCta);
        AnexarBloco(sb, "Finalização", dto.RoteiroFinalizacao);
        if (!string.IsNullOrWhiteSpace(dto.Instrucoes)) sb.AppendLine($"\nPedido do autor: {dto.Instrucoes.Trim()}");

        var json = await _ia.GerarJsonAsync(instrucoes, [new ConteudoIa.Texto(sb.ToString())], "revisao_roteiro", SchemaRevisao(), ct);
        return new StudioRoteiroRevisaoDTO
        {
            Comentarios = Strings(json, "comentarios"),
            Hook = Texto(json, "hook"),
            Desenvolvimento = Texto(json, "desenvolvimento"),
            Cta = Texto(json, "cta"),
            Finalizacao = Texto(json, "finalizacao")
        };
    }

    // ── Shorts ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Sugere de 3 a 5 trechos autocontidos. Usa os clipes da sequência do vídeo; se ela estiver vazia,
    /// todos os clipes com fala da ideia.
    /// </summary>
    public async Task<List<StudioShortSugestaoDTO>> SugerirShortsAsync(Guid usuarioId, Guid videoId, CancellationToken ct)
    {
        GarantirConfigurado();
        var (video, ideia) = await CarregarAsync(usuarioId, videoId, ct);

        var idsSequencia = await _context.StudioSequenciaItens.AsNoTracking()
            .Where(s => s.VideoId == videoId).Select(s => s.ClipeId).Distinct().ToListAsync(ct);

        var consulta = _context.StudioClipes.AsNoTracking()
            .Include(c => c.Trechos)
            .Where(c => c.Gravacao.IdeiaId == ideia.Id && c.Transcrito);
        consulta = idsSequencia.Count > 0
            ? consulta.Where(c => idsSequencia.Contains(c.Id))
            : consulta.Where(c => c.Classificacao == StudioClipeClassificacao.Fala);

        var clipes = await consulta.OrderBy(c => c.Gravacao.DtCriacao).ThenBy(c => c.Ordem).ToListAsync(ct);
        if (clipes.Count == 0)
            throw new InvalidOperationException("Ainda não há transcrição. Importe a gravação e espere a transcrição terminar.");

        // Linhas compactas: [c3 12.4-18.9] texto  (repetições descartadas ficam de fora)
        var referencias = new Dictionary<string, StudioClipe>();
        var sb = new StringBuilder();
        for (var k = 0; k < clipes.Count && sb.Length < MaximoCaracteresTranscricao; k++)
        {
            var refClipe = $"c{k + 1}";
            referencias[refClipe] = clipes[k];
            foreach (var t in clipes[k].Trechos.Where(t => t.GrupoRepeticao is null || t.MelhorDoGrupo).OrderBy(t => t.Ordem))
                sb.AppendLine($"[{refClipe} {F(t.Inicio)}-{F(t.Fim)}] {t.Texto}");
        }

        var instrucoes = $"""
            Você é editor de shorts/reels de um canal brasileiro sobre lugares e história.
            Abaixo está a transcrição das gravações, linha a linha: [clipe inicio-fim] texto (tempos em segundos).
            Encontre de 3 a 5 trechos de 20 a 60 segundos, cada um DENTRO DE UM ÚNICO CLIPE, que se sustentem sozinhos
            (façam sentido sem o resto do vídeo) e tenham gancho forte nos 3 primeiros segundos.
            Use exatamente os tempos de início e fim das linhas (início de uma linha, fim de outra linha do mesmo clipe).
            Para cada trecho: título curto do short, a frase de gancho, e o motivo da escolha em uma frase.
            """;

        var json = await _ia.GerarJsonAsync(
            instrucoes,
            [new ConteudoIa.Texto($"Vídeo: {video.Titulo}\nIdeia: {ideia.Titulo}\n\n{sb}")],
            "sugestoes_shorts", SchemaShorts(), ct);

        var sugestoes = new List<StudioShortSugestaoDTO>();
        foreach (var s in json.GetProperty("sugestoes").EnumerateArray())
        {
            var refClipe = s.GetProperty("clipe").GetString() ?? "";
            if (!referencias.TryGetValue(refClipe, out var clipe)) continue;

            var inicio = Math.Max(0, (decimal)s.GetProperty("inicio").GetDouble());
            var fim = Math.Min(clipe.DuracaoSeg, (decimal)s.GetProperty("fim").GetDouble());
            if (fim - inicio < 5) continue;

            sugestoes.Add(new StudioShortSugestaoDTO
            {
                ClipeId = clipe.Id,
                ClipeNome = clipe.NomeArquivo,
                Inicio = Math.Round(inicio, 3),
                Fim = Math.Round(fim, 3),
                Titulo = s.GetProperty("titulo").GetString() ?? "",
                Gancho = s.GetProperty("gancho").GetString() ?? "",
                Motivo = s.GetProperty("motivo").GetString() ?? "",
                Texto = string.Join(' ', clipe.Trechos
                    .Where(t => t.Fim > inicio && t.Inicio < fim && (t.GrupoRepeticao is null || t.MelhorDoGrupo))
                    .OrderBy(t => t.Ordem).Select(t => t.Texto))
            });
        }
        _logger.LogInformation("Shorts sugeridos para o vídeo {VideoId}: {Total}", videoId, sugestoes.Count);
        return sugestoes;
    }

    // ── Apoio ───────────────────────────────────────────────────────────────

    private void GarantirConfigurado()
    {
        if (!_ia.Configurado)
            throw new InvalidOperationException("A integração com IA não está configurada no servidor (OpenAI:ApiKey).");
    }

    private async Task<(StudioVideo Video, StudioIdeia Ideia)> CarregarAsync(Guid usuarioId, Guid videoId, CancellationToken ct)
    {
        var video = await _context.StudioVideos.AsNoTracking().Include(v => v.Ideia)
            .FirstOrDefaultAsync(v => v.Id == videoId && v.Ideia.UsuarioId == usuarioId, ct)
            ?? throw new ArgumentException($"Vídeo com ID {videoId} não encontrado.");
        return (video, video.Ideia);
    }

    private static void AnexarBloco(StringBuilder sb, string nome, string? texto)
    {
        if (!string.IsNullOrWhiteSpace(texto)) sb.AppendLine($"\n{nome}:\n{texto.Trim()}");
    }

    private static List<string> Strings(JsonElement json, string nome) =>
        json.GetProperty(nome).EnumerateArray().Select(e => e.GetString() ?? "").Where(s => s.Trim().Length > 0).ToList();

    private static string? Texto(JsonElement json, string nome)
    {
        var e = json.GetProperty(nome);
        return e.ValueKind == JsonValueKind.String && e.GetString()!.Trim().Length > 0 ? e.GetString()!.Trim() : null;
    }

    private static string F(decimal d) => d.ToString("0.0", CultureInfo.InvariantCulture);

    private static JsonObject SchemaRoteiro() => (JsonObject)JsonNode.Parse("""
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["hooks", "desenvolvimento", "ctas", "finalizacoes", "cenas"],
          "properties": {
            "hooks": { "type": "array", "items": { "type": "string" } },
            "desenvolvimento": { "type": "string" },
            "ctas": {
              "type": "array",
              "items": {
                "type": "object",
                "additionalProperties": false,
                "required": ["texto", "momento"],
                "properties": { "texto": { "type": "string" }, "momento": { "type": "string" } }
              }
            },
            "finalizacoes": { "type": "array", "items": { "type": "string" } },
            "cenas": {
              "type": "array",
              "items": {
                "type": "object",
                "additionalProperties": false,
                "required": ["bloco", "cena"],
                "properties": { "bloco": { "type": "string" }, "cena": { "type": "string" } }
              }
            }
          }
        }
        """)!;

    private static JsonObject SchemaRevisao() => (JsonObject)JsonNode.Parse("""
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["comentarios", "hook", "desenvolvimento", "cta", "finalizacao"],
          "properties": {
            "comentarios": { "type": "array", "items": { "type": "string" } },
            "hook": { "type": ["string", "null"] },
            "desenvolvimento": { "type": ["string", "null"] },
            "cta": { "type": ["string", "null"] },
            "finalizacao": { "type": ["string", "null"] }
          }
        }
        """)!;

    private static JsonObject SchemaShorts() => (JsonObject)JsonNode.Parse("""
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["sugestoes"],
          "properties": {
            "sugestoes": {
              "type": "array",
              "items": {
                "type": "object",
                "additionalProperties": false,
                "required": ["clipe", "inicio", "fim", "titulo", "gancho", "motivo"],
                "properties": {
                  "clipe": { "type": "string" },
                  "inicio": { "type": "number" },
                  "fim": { "type": "number" },
                  "titulo": { "type": "string" },
                  "gancho": { "type": "string" },
                  "motivo": { "type": "string" }
                }
              }
            }
          }
        }
        """)!;
}
