using System.Text.Json;
using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Domain.Entities.Studio;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>Transcrição do áudio de um vídeo: pedido ao agente local, resultado e frases com tempo.</summary>
public class StudioTranscricaoService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Primeira versão do agente que entende "transcrever áudio".</summary>
    private static readonly Version VersaoMinimaAgente = new(2, 0, 0);

    // Tamanho de cada legenda
    private const double PausaFimDeFrase = 0.8;
    private const double DuracaoMaxima = 7;
    private const int CaracteresMaximos = 84;

    private readonly CultivaDbContext _context;
    private readonly StudioTarefaService _tarefas;

    public StudioTranscricaoService(CultivaDbContext context, StudioTarefaService tarefas)
    {
        _context = context;
        _tarefas = tarefas;
    }

    public async Task<StudioTranscricaoDTO?> ObterAsync(Guid usuarioId, Guid producaoId)
    {
        var t = await _context.StudioTranscricoes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ProducaoId == producaoId && x.Producao.UsuarioId == usuarioId);
        return t is null ? null : Mapear(t, await _tarefas.UltimaAsync(usuarioId, t.Id));
    }

    /// <summary>Põe o áudio na fila do agente. A transcrição anterior só é trocada quando a nova terminar.</summary>
    public async Task<StudioTranscricaoDTO> PedirAsync(Guid usuarioId, Guid producaoId, StudioTranscricaoPedirDTO dto)
    {
        var caminho = (dto.Caminho ?? "").Trim().Trim('"').TrimEnd('\\', '/');
        if (caminho.Length < 3)
            throw new ArgumentException("Informe a pasta ou o arquivo de áudio (ex.: D:\\Videos\\Santos\\audio.wav).");
        if (caminho.Length > 500)
            throw new ArgumentException("O caminho é longo demais.");

        if (!await _context.StudioProducoes.AnyAsync(p => p.Id == producaoId && p.UsuarioId == usuarioId))
            throw new ArgumentException($"Vídeo com ID {producaoId} não encontrado.");

        var versao = await _context.StudioConfiguracoes.Where(c => c.UsuarioId == usuarioId).Select(c => c.AgenteVersao).FirstOrDefaultAsync();
        if (Version.TryParse(versao, out var v) && v < VersaoMinimaAgente)
            throw new InvalidOperationException(
                $"O agente deste PC está na versão {versao}, do Studio antigo. Atualize rodando deploy\\instalar-agente-studio.ps1 e tente de novo.");

        var t = await _context.StudioTranscricoes.FirstOrDefaultAsync(x => x.ProducaoId == producaoId);
        if (t is null)
        {
            t = new StudioTranscricao { ProducaoId = producaoId };
            _context.StudioTranscricoes.Add(t);
        }
        else if (StudioTarefaService.Ativa(await _tarefas.UltimaAsync(usuarioId, t.Id)))
            throw new InvalidOperationException("Já existe uma transcrição em andamento para este vídeo.");

        t.Caminho = caminho;
        t.Status = StudioTranscricaoStatus.Pendente;
        t.DtAtualizacao = DateTime.UtcNow;
        var tarefa = _tarefas.Enfileirar(usuarioId, StudioTarefaTipo.TranscreverAudio, t.Id, new { transcricaoId = t.Id, caminho });

        var etapa = await EtapaAsync(producaoId);
        if (etapa?.Status == StudioEtapaStatus.Pendente) etapa.Status = StudioEtapaStatus.EmAndamento;

        await _context.SaveChangesAsync();
        return Mapear(t, tarefa);
    }

    public async Task CancelarAsync(Guid usuarioId, Guid producaoId)
    {
        var t = await _context.StudioTranscricoes
            .FirstOrDefaultAsync(x => x.ProducaoId == producaoId && x.Producao.UsuarioId == usuarioId)
            ?? throw new ArgumentException("Transcrição não encontrada.");
        var tarefa = await _tarefas.UltimaAsync(usuarioId, t.Id);
        if (tarefa is null || !StudioTarefaService.Ativa(tarefa)) return;

        tarefa.Status = StudioTarefaStatus.Cancelada;
        tarefa.Mensagem = "Cancelada pelo usuário.";
        tarefa.DtFim = DateTime.UtcNow;
        t.Status = StudioTranscricaoStatus.Cancelada;
        await _context.SaveChangesAsync();
    }

    /// <summary>Resultado enviado pelo agente. Também conclui a etapa de transcrição.</summary>
    public async Task SalvarResultadoAsync(Guid usuarioId, Guid tarefaId, AgenteTranscricaoDTO dto)
    {
        var tarefa = await _context.StudioTarefas.FirstOrDefaultAsync(x => x.Id == tarefaId && x.UsuarioId == usuarioId)
            ?? throw new ArgumentException($"Tarefa com ID {tarefaId} não encontrada.");
        if (tarefa.Status == StudioTarefaStatus.Cancelada) return;

        var t = await _context.StudioTranscricoes
            .FirstOrDefaultAsync(x => x.Id == tarefa.ReferenciaId && x.Producao.UsuarioId == usuarioId)
            ?? throw new ArgumentException("Transcrição não encontrada: o vídeo foi excluído.");

        var segmentos = MontarSegmentos(dto.Palavras);
        if (segmentos.Count == 0)
            throw new ArgumentException("Nenhuma fala foi encontrada neste áudio.");

        t.Arquivo = dto.Arquivo.Length <= 500 ? dto.Arquivo : dto.Arquivo[..500];
        t.DuracaoSeg = Math.Round(dto.DuracaoSeg, 3);
        t.SegmentosJson = JsonSerializer.Serialize(segmentos, Json);
        t.Status = StudioTranscricaoStatus.Pronta;
        t.DtTranscricao = DateTime.UtcNow;

        var etapa = await EtapaAsync(t.ProducaoId);
        if (etapa is not null && etapa.Status != StudioEtapaStatus.Concluida)
        {
            etapa.Status = StudioEtapaStatus.Concluida;
            etapa.DtConclusao = DateTime.UtcNow;
        }
        await _context.SaveChangesAsync();
    }

    private Task<StudioEtapa?> EtapaAsync(Guid producaoId) =>
        _context.StudioEtapas.FirstOrDefaultAsync(e => e.ProducaoId == producaoId && e.Tipo == StudioEtapaTipo.Transcricao);

    // ── Frases ──────────────────────────────────────────────────────────────

    /// <summary>Junta as palavras em legendas: quebra na pontuação, em pausas e no tamanho máximo.</summary>
    public static List<StudioSegmentoDTO> MontarSegmentos(IReadOnlyList<AgentePalavraDTO> palavras)
    {
        var segmentos = new List<StudioSegmentoDTO>();
        var atual = new List<AgentePalavraDTO>();
        var tamanho = 0;

        void Fechar()
        {
            if (atual.Count == 0) return;
            segmentos.Add(new StudioSegmentoDTO
            {
                I = Math.Round(atual[0].I, 3),
                F = Math.Round(atual[^1].F, 3),
                T = string.Join(' ', atual.Select(p => p.T.Trim()))
            });
            atual.Clear();
            tamanho = 0;
        }

        foreach (var p in palavras)
        {
            var texto = p.T.Trim();
            if (texto.Length == 0) continue;
            if (atual.Count > 0 && (p.I - atual[^1].F > PausaFimDeFrase
                || p.F - atual[0].I > DuracaoMaxima
                || tamanho + texto.Length + 1 > CaracteresMaximos))
                Fechar();
            atual.Add(p);
            tamanho += texto.Length + 1;
            if (texto[^1] is '.' or '?' or '!') Fechar();
        }
        Fechar();
        return segmentos;
    }

    public static List<StudioSegmentoDTO> LerSegmentos(string? json) =>
        string.IsNullOrWhiteSpace(json) ? new() : JsonSerializer.Deserialize<List<StudioSegmentoDTO>>(json, Json) ?? new();

    public static StudioTranscricaoDTO Mapear(StudioTranscricao t, StudioTarefa? tarefa) => new()
    {
        Id = t.Id,
        Caminho = t.Caminho,
        Arquivo = t.Arquivo,
        Status = t.Status,
        DuracaoSeg = t.DuracaoSeg,
        DtTranscricao = t.DtTranscricao,
        Segmentos = LerSegmentos(t.SegmentosJson),
        Tarefa = tarefa is null ? null : StudioTarefaService.Mapear(tarefa)
    };
}
