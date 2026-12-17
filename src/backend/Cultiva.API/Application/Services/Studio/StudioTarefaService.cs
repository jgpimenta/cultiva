using System.Text.Json;
using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Domain.Entities.Studio;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>Fila de tarefas do agente local.</summary>
public class StudioTarefaService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly CultivaDbContext _context;
    private readonly ILogger<StudioTarefaService> _logger;

    public StudioTarefaService(CultivaDbContext context, ILogger<StudioTarefaService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>Adiciona à fila (sem salvar: quem chama salva junto com o resto).</summary>
    public StudioTarefa Enfileirar(Guid usuarioId, StudioTarefaTipo tipo, Guid referenciaId, object? parametros)
    {
        var tarefa = new StudioTarefa
        {
            UsuarioId = usuarioId,
            Tipo = tipo,
            ReferenciaId = referenciaId,
            ParametrosJson = parametros is null ? null : JsonSerializer.Serialize(parametros, Json),
            Status = StudioTarefaStatus.Pendente,
            DtCriacao = DateTime.UtcNow,
            Ativo = true
        };
        _context.StudioTarefas.Add(tarefa);
        return tarefa;
    }

    public async Task<List<StudioTarefaDTO>> ListarAsync(Guid usuarioId, Guid? referenciaId, int limite = 20) =>
        await _context.StudioTarefas.AsNoTracking()
            .Where(t => t.UsuarioId == usuarioId && (referenciaId == null || t.ReferenciaId == referenciaId))
            .OrderByDescending(t => t.DtCriacao)
            .Take(limite)
            .Select(t => Mapear(t))
            .ToListAsync();

    public async Task CancelarAsync(Guid usuarioId, Guid id)
    {
        var t = await _context.StudioTarefas.FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId)
            ?? throw new ArgumentException($"Tarefa com ID {id} não encontrada.");
        if (t.Status is StudioTarefaStatus.Concluida or StudioTarefaStatus.Erro or StudioTarefaStatus.Cancelada) return;
        t.Status = StudioTarefaStatus.Cancelada;
        t.DtFim = DateTime.UtcNow;
        t.Mensagem = "Cancelada pelo usuário.";
        await _context.SaveChangesAsync();
    }

    // ── Agente ──────────────────────────────────────────────────────────────

    /// <summary>Pega e trava a tarefa pendente mais antiga do usuário.</summary>
    public async Task<AgenteTarefaDTO?> ProximaAsync(Guid usuarioId)
    {
        var t = await _context.StudioTarefas
            .Where(x => x.UsuarioId == usuarioId && x.Status == StudioTarefaStatus.Pendente)
            .OrderBy(x => x.DtCriacao)
            .FirstOrDefaultAsync();
        if (t is null) return null;

        t.Status = StudioTarefaStatus.EmExecucao;
        t.DtInicio = DateTime.UtcNow;
        t.Progresso = 0;
        t.Mensagem = "Iniciando...";
        await _context.SaveChangesAsync();

        return new AgenteTarefaDTO
        {
            Id = t.Id,
            Tipo = t.Tipo,
            ReferenciaId = t.ReferenciaId,
            Parametros = t.ParametrosJson is null ? null : JsonSerializer.Deserialize<JsonElement>(t.ParametrosJson)
        };
    }

    /// <summary>O agente reiniciou: o que estava em execução volta para a fila.</summary>
    public async Task<int> DevolverEmExecucaoAsync(Guid usuarioId)
    {
        var presas = await _context.StudioTarefas
            .Where(x => x.UsuarioId == usuarioId && x.Status == StudioTarefaStatus.EmExecucao)
            .ToListAsync();
        foreach (var t in presas)
        {
            t.Status = StudioTarefaStatus.Pendente;
            t.Mensagem = "Retomada após o agente reiniciar.";
            t.Progresso = 0;
        }
        await _context.SaveChangesAsync();
        return presas.Count;
    }

    /// <summary>Devolve false se a tarefa foi cancelada (o agente deve parar).</summary>
    public async Task<bool> ProgressoAsync(Guid usuarioId, Guid id, AgenteProgressoDTO dto)
    {
        var t = await ObterAsync(usuarioId, id);
        if (t.Status == StudioTarefaStatus.Cancelada) return false;

        t.Progresso = Math.Min((byte)100, dto.Progresso);
        t.Mensagem = Cortar(dto.Mensagem);

        if (dto.StatusGravacao is { } status && t.Tipo is StudioTarefaTipo.Importar or StudioTarefaTipo.Transcrever)
        {
            var g = await _context.StudioGravacoes.FirstOrDefaultAsync(x => x.Id == t.ReferenciaId);
            if (g is not null)
            {
                g.Status = status;
                g.Mensagem = t.Mensagem;
            }
        }
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task ConcluirAsync(Guid usuarioId, Guid id, AgenteConcluirDTO dto)
    {
        var t = await ObterAsync(usuarioId, id);
        if (t.Status == StudioTarefaStatus.Cancelada) return;

        t.Status = dto.Sucesso ? StudioTarefaStatus.Concluida : StudioTarefaStatus.Erro;
        t.Progresso = dto.Sucesso ? (byte)100 : t.Progresso;
        t.Mensagem = Cortar(dto.Mensagem) ?? (dto.Sucesso ? "Concluída." : "Erro no agente.");
        t.ResultadoJson = dto.Resultado?.GetRawText();
        t.DtFim = DateTime.UtcNow;

        switch (t.Tipo)
        {
            case StudioTarefaTipo.Importar or StudioTarefaTipo.Transcrever:
                var g = await _context.StudioGravacoes.Include(x => x.Clipes)
                    .FirstOrDefaultAsync(x => x.Id == t.ReferenciaId);
                if (g is not null)
                {
                    g.Status = dto.Sucesso ? StudioGravacaoStatus.Pronta : StudioGravacaoStatus.Erro;
                    g.Mensagem = t.Mensagem;
                    g.TotalClipes = g.Clipes.Count(c => c.Ativo);
                    g.DuracaoTotalSeg = g.Clipes.Where(c => c.Ativo).Sum(c => c.DuracaoSeg);
                }
                break;

            case StudioTarefaTipo.Exportar when dto.Sucesso:
                var v = await _context.StudioVideos.FirstOrDefaultAsync(x => x.Id == t.ReferenciaId);
                if (v is not null && v.Status < StudioVideoStatus.Exportado)
                {
                    v.Status = StudioVideoStatus.Exportado;
                    v.DtAtualizacao = DateTime.UtcNow;
                }
                break;
        }

        await _context.SaveChangesAsync();
        _logger.LogInformation("Tarefa {TarefaId} ({Tipo}) terminou: {Status}", t.Id, t.Tipo, t.Status);
    }

    private async Task<StudioTarefa> ObterAsync(Guid usuarioId, Guid id) =>
        await _context.StudioTarefas.FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId)
        ?? throw new ArgumentException($"Tarefa com ID {id} não encontrada.");

    private static string? Cortar(string? s) => s is null ? null : s.Length <= 2000 ? s : s[..2000];

    public static StudioTarefaDTO Mapear(StudioTarefa t) => new()
    {
        Id = t.Id,
        Tipo = t.Tipo,
        ReferenciaId = t.ReferenciaId,
        Status = t.Status,
        Progresso = t.Progresso,
        Mensagem = t.Mensagem,
        ResultadoJson = t.ResultadoJson,
        DtCriacao = t.DtCriacao,
        DtInicio = t.DtInicio,
        DtFim = t.DtFim
    };
}
