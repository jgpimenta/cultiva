using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Domain.Entities.Studio;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>Ideias do Studio: o ponto de partida de todo vídeo.</summary>
public class StudioIdeiaService
{
    private readonly CultivaDbContext _context;
    private readonly ILogger<StudioIdeiaService> _logger;

    public StudioIdeiaService(CultivaDbContext context, ILogger<StudioIdeiaService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<StudioIdeiaResponseDTO>> ListarAsync(Guid usuarioId) =>
        await _context.StudioIdeias.AsNoTracking()
            .Where(i => i.UsuarioId == usuarioId)
            .OrderByDescending(i => i.Prioridade)
            .ThenByDescending(i => i.DtAtualizacao ?? i.DtCriacao)
            .Select(i => new StudioIdeiaResponseDTO
            {
                Id = i.Id,
                Titulo = i.Titulo,
                Descricao = i.Descricao,
                Local = i.Local,
                Formato = i.Formato,
                Status = i.Status,
                Prioridade = i.Prioridade,
                Tags = i.Tags,
                Notas = i.Notas,
                TotalLongos = i.Videos.Count(v => v.Tipo == StudioVideoTipo.Longo),
                TotalShorts = i.Videos.Count(v => v.Tipo == StudioVideoTipo.Short),
                DtCriacao = i.DtCriacao,
                DtAtualizacao = i.DtAtualizacao
            })
            .ToListAsync();

    public async Task<StudioIdeiaResponseDTO> ObterAsync(Guid usuarioId, Guid id)
    {
        var ideia = await _context.StudioIdeias.AsNoTracking()
            .Include(i => i.Videos).ThenInclude(v => v.VideoOrigem)
            .FirstOrDefaultAsync(i => i.Id == id && i.UsuarioId == usuarioId)
            ?? throw new ArgumentException($"Ideia com ID {id} não encontrada.");

        var dto = Mapear(ideia);
        dto.Videos = ideia.Videos
            .OrderBy(v => v.Tipo)
            .ThenBy(v => v.DtCriacao)
            .Select(StudioVideoService.MapearResumo)
            .ToList();
        return dto;
    }

    public async Task<StudioIdeiaResponseDTO> CriarAsync(Guid usuarioId, StudioIdeiaRequestDTO dto)
    {
        Validar(dto);
        var ideia = new StudioIdeia { UsuarioId = usuarioId, DtCriacao = DateTime.UtcNow, Ativo = true };
        Aplicar(ideia, dto);

        _context.StudioIdeias.Add(ideia);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Ideia do Studio criada: {IdeiaId}", ideia.Id);
        return Mapear(ideia);
    }

    public async Task<StudioIdeiaResponseDTO> AtualizarAsync(Guid usuarioId, Guid id, StudioIdeiaRequestDTO dto)
    {
        Validar(dto);
        var ideia = await ObterDoUsuarioAsync(usuarioId, id);
        Aplicar(ideia, dto);
        ideia.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return await ObterAsync(usuarioId, id);
    }

    public async Task<StudioIdeiaResponseDTO> AlterarStatusAsync(Guid usuarioId, Guid id, StudioIdeiaStatus status)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentException("Status inválido.");

        var ideia = await ObterDoUsuarioAsync(usuarioId, id);
        ideia.Status = status;
        ideia.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return await ObterAsync(usuarioId, id);
    }

    /// <summary>Exclusão lógica da ideia e de todos os vídeos dela.</summary>
    public async Task ExcluirAsync(Guid usuarioId, Guid id)
    {
        var ideia = await _context.StudioIdeias
            .Include(i => i.Videos)
            .FirstOrDefaultAsync(i => i.Id == id && i.UsuarioId == usuarioId)
            ?? throw new ArgumentException($"Ideia com ID {id} não encontrada.");

        var agora = DateTime.UtcNow;
        ideia.Ativo = false;
        ideia.DtAtualizacao = agora;
        foreach (var video in ideia.Videos)
        {
            video.Ativo = false;
            video.DtAtualizacao = agora;
        }
        await _context.SaveChangesAsync();
    }

    internal async Task<StudioIdeia> ObterDoUsuarioAsync(Guid usuarioId, Guid id) =>
        await _context.StudioIdeias.FirstOrDefaultAsync(i => i.Id == id && i.UsuarioId == usuarioId)
        ?? throw new ArgumentException($"Ideia com ID {id} não encontrada.");

    private static void Validar(StudioIdeiaRequestDTO dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Titulo))
            throw new ArgumentException("O título da ideia é obrigatório.");
        if (!Enum.IsDefined(dto.Formato))
            throw new ArgumentException("Formato inválido.");
        if (!Enum.IsDefined(dto.Status))
            throw new ArgumentException("Status inválido.");
        if (dto.Prioridade is < 1 or > 5)
            throw new ArgumentException("A prioridade vai de 1 a 5.");
    }

    private static void Aplicar(StudioIdeia ideia, StudioIdeiaRequestDTO dto)
    {
        ideia.Titulo = dto.Titulo.Trim();
        ideia.Descricao = Limpar(dto.Descricao);
        ideia.Local = Limpar(dto.Local);
        ideia.Formato = dto.Formato;
        ideia.Status = dto.Status;
        ideia.Prioridade = dto.Prioridade;
        ideia.Tags = NormalizarTags(dto.Tags);
        ideia.Notas = Limpar(dto.Notas);
    }

    /// <summary>"a,  b ,A" vira "a, b" (sem vazias e sem repetidas).</summary>
    private static string? NormalizarTags(string? tags)
    {
        if (string.IsNullOrWhiteSpace(tags)) return null;
        var lista = tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return lista.Count == 0 ? null : string.Join(", ", lista);
    }

    internal static string? Limpar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private static StudioIdeiaResponseDTO Mapear(StudioIdeia i) => new()
    {
        Id = i.Id,
        Titulo = i.Titulo,
        Descricao = i.Descricao,
        Local = i.Local,
        Formato = i.Formato,
        Status = i.Status,
        Prioridade = i.Prioridade,
        Tags = i.Tags,
        Notas = i.Notas,
        TotalLongos = i.Videos.Count(v => v.Ativo && v.Tipo == StudioVideoTipo.Longo),
        TotalShorts = i.Videos.Count(v => v.Ativo && v.Tipo == StudioVideoTipo.Short),
        DtCriacao = i.DtCriacao,
        DtAtualizacao = i.DtAtualizacao
    };
}
