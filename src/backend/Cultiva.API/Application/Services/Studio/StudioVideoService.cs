using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Domain.Entities.Studio;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>Vídeos (longos e shorts) do Studio. Todo vídeo pertence a uma ideia.</summary>
public class StudioVideoService
{
    private readonly CultivaDbContext _context;
    private readonly StudioIdeiaService _ideias;
    private readonly ILogger<StudioVideoService> _logger;

    public StudioVideoService(CultivaDbContext context, StudioIdeiaService ideias, ILogger<StudioVideoService> logger)
    {
        _context = context;
        _ideias = ideias;
        _logger = logger;
    }

    public async Task<StudioVideoResponseDTO> CriarAsync(Guid usuarioId, Guid ideiaId, StudioVideoCriarDTO dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Titulo))
            throw new ArgumentException("O título do vídeo é obrigatório.");
        if (!Enum.IsDefined(dto.Tipo))
            throw new ArgumentException("Tipo de vídeo inválido.");
        if (dto.Proporcao is { } p && !Enum.IsDefined(p))
            throw new ArgumentException("Proporção inválida.");

        var ideia = await _ideias.ObterDoUsuarioAsync(usuarioId, ideiaId);
        var origemId = await ValidarOrigemAsync(ideiaId, dto.Tipo, dto.VideoOrigemId, null);

        var video = new StudioVideo
        {
            IdeiaId = ideia.Id,
            Tipo = dto.Tipo,
            Titulo = dto.Titulo.Trim(),
            VideoOrigemId = origemId,
            Proporcao = dto.Proporcao
                ?? (dto.Tipo == StudioVideoTipo.Short ? StudioProporcao.Vertical9x16 : StudioProporcao.Horizontal16x9),
            Status = StudioVideoStatus.Planejamento,
            NormalizarVolume = true,
            Ativo = true,
            DtCriacao = DateTime.UtcNow
        };

        // Primeiro vídeo de uma ideia ainda não iniciada: a ideia entra em produção
        if (ideia.Status is StudioIdeiaStatus.Ideia or StudioIdeiaStatus.Aprovada)
        {
            ideia.Status = StudioIdeiaStatus.EmProducao;
            ideia.DtAtualizacao = DateTime.UtcNow;
        }

        _context.StudioVideos.Add(video);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Vídeo do Studio criado: {VideoId} ({Tipo}) na ideia {IdeiaId}", video.Id, video.Tipo, ideiaId);
        return await ObterAsync(usuarioId, video.Id);
    }

    public async Task<StudioVideoResponseDTO> ObterAsync(Guid usuarioId, Guid id)
    {
        var video = await _context.StudioVideos.AsNoTracking()
            .Include(v => v.Ideia)
            .Include(v => v.VideoOrigem)
            .FirstOrDefaultAsync(v => v.Id == id && v.Ideia.UsuarioId == usuarioId)
            ?? throw new ArgumentException($"Vídeo com ID {id} não encontrado.");

        var longos = await _context.StudioVideos.AsNoTracking()
            .Where(v => v.IdeiaId == video.IdeiaId && v.Tipo == StudioVideoTipo.Longo && v.Id != video.Id)
            .OrderBy(v => v.DtCriacao)
            .ToListAsync();

        var dto = new StudioVideoResponseDTO
        {
            IdeiaId = video.IdeiaId,
            IdeiaTitulo = video.Ideia.Titulo,
            NormalizarVolume = video.NormalizarVolume,
            RoteiroHook = video.RoteiroHook,
            RoteiroDesenvolvimento = video.RoteiroDesenvolvimento,
            RoteiroCta = video.RoteiroCta,
            RoteiroFinalizacao = video.RoteiroFinalizacao,
            RoteiroNotas = video.RoteiroNotas,
            RoteiroGeradoPorIa = video.RoteiroGeradoPorIa,
            RoteiroInstrucoes = video.RoteiroInstrucoes,
            LongosDaIdeia = longos.Select(MapearResumo).ToList()
        };
        PreencherResumo(dto, video);
        return dto;
    }

    public async Task<StudioVideoResponseDTO> AtualizarAsync(Guid usuarioId, Guid id, StudioVideoAtualizarDTO dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Titulo))
            throw new ArgumentException("O título do vídeo é obrigatório.");
        if (!Enum.IsDefined(dto.Status))
            throw new ArgumentException("Status inválido.");
        if (!Enum.IsDefined(dto.Proporcao))
            throw new ArgumentException("Proporção inválida.");

        var video = await ObterDoUsuarioAsync(usuarioId, id);

        video.Titulo = dto.Titulo.Trim();
        video.Status = dto.Status;
        video.DataGravacao = dto.DataGravacao;
        video.Proporcao = dto.Proporcao;
        video.NormalizarVolume = dto.NormalizarVolume;
        video.VideoOrigemId = await ValidarOrigemAsync(video.IdeiaId, video.Tipo, dto.VideoOrigemId, video.Id);
        video.RoteiroHook = StudioIdeiaService.Limpar(dto.RoteiroHook);
        video.RoteiroDesenvolvimento = StudioIdeiaService.Limpar(dto.RoteiroDesenvolvimento);
        video.RoteiroCta = StudioIdeiaService.Limpar(dto.RoteiroCta);
        video.RoteiroFinalizacao = StudioIdeiaService.Limpar(dto.RoteiroFinalizacao);
        video.RoteiroNotas = StudioIdeiaService.Limpar(dto.RoteiroNotas);
        video.RoteiroGeradoPorIa = dto.RoteiroGeradoPorIa;
        video.RoteiroInstrucoes = StudioIdeiaService.Limpar(dto.RoteiroInstrucoes);
        video.DtAtualizacao = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return await ObterAsync(usuarioId, id);
    }

    /// <summary>Exclusão lógica. Shorts que saíam deste vídeo ficam sem origem.</summary>
    public async Task ExcluirAsync(Guid usuarioId, Guid id)
    {
        var video = await ObterDoUsuarioAsync(usuarioId, id);
        var agora = DateTime.UtcNow;

        var shorts = await _context.StudioVideos.Where(v => v.VideoOrigemId == id).ToListAsync();
        foreach (var s in shorts)
        {
            s.VideoOrigemId = null;
            s.DtAtualizacao = agora;
        }

        video.Ativo = false;
        video.DtAtualizacao = agora;
        await _context.SaveChangesAsync();
    }

    private async Task<StudioVideo> ObterDoUsuarioAsync(Guid usuarioId, Guid id) =>
        await _context.StudioVideos
            .FirstOrDefaultAsync(v => v.Id == id && v.Ideia.UsuarioId == usuarioId)
        ?? throw new ArgumentException($"Vídeo com ID {id} não encontrado.");

    /// <summary>Origem só vale para short e precisa ser um vídeo longo da mesma ideia.</summary>
    private async Task<Guid?> ValidarOrigemAsync(Guid ideiaId, StudioVideoTipo tipo, Guid? origemId, Guid? proprioId)
    {
        if (origemId is null) return null;
        if (tipo != StudioVideoTipo.Short)
            throw new ArgumentException("Só um short pode ter vídeo de origem.");
        if (origemId == proprioId)
            throw new ArgumentException("O vídeo não pode ser a origem dele mesmo.");

        var valido = await _context.StudioVideos.AnyAsync(v =>
            v.Id == origemId && v.IdeiaId == ideiaId && v.Tipo == StudioVideoTipo.Longo);
        if (!valido)
            throw new ArgumentException("O vídeo de origem precisa ser um vídeo longo da mesma ideia.");
        return origemId;
    }

    internal static StudioVideoResumoDTO MapearResumo(StudioVideo v)
    {
        var dto = new StudioVideoResumoDTO();
        PreencherResumo(dto, v);
        return dto;
    }

    private static void PreencherResumo(StudioVideoResumoDTO dto, StudioVideo v)
    {
        dto.Id = v.Id;
        dto.Tipo = v.Tipo;
        dto.Titulo = v.Titulo;
        dto.Status = v.Status;
        dto.Proporcao = v.Proporcao;
        dto.DataGravacao = v.DataGravacao;
        dto.VideoOrigemId = v.VideoOrigemId;
        dto.VideoOrigemTitulo = v.VideoOrigem is { Ativo: true } o ? o.Titulo : null;
        dto.TemRoteiro = !string.IsNullOrWhiteSpace(v.RoteiroHook)
            || !string.IsNullOrWhiteSpace(v.RoteiroDesenvolvimento)
            || !string.IsNullOrWhiteSpace(v.RoteiroCta)
            || !string.IsNullOrWhiteSpace(v.RoteiroFinalizacao);
        dto.DtCriacao = v.DtCriacao;
    }
}
