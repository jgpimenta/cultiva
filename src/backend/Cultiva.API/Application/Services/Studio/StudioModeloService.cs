using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Domain.Entities.Studio;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>Modelo do workflow (etapas que entram em cada vídeo novo) e prompts prontos do usuário.</summary>
public class StudioModeloService
{
    private readonly CultivaDbContext _context;

    public StudioModeloService(CultivaDbContext context) => _context = context;

    // ── Etapas ──────────────────────────────────────────────────────────────

    public async Task<List<StudioEtapaModeloDTO>> ListarAsync(Guid usuarioId)
    {
        var modelos = await ObterOuCriarAsync(usuarioId);
        var prompts = await _context.StudioPrompts.AsNoTracking()
            .Where(p => p.UsuarioId == usuarioId).OrderBy(p => p.Ordem).ToListAsync();
        return modelos.Select(m => new StudioEtapaModeloDTO
        {
            Id = m.Id,
            Tipo = m.Tipo,
            Fase = m.Fase,
            Nome = m.Nome,
            Dica = m.Dica,
            Instrucoes = m.Instrucoes,
            Checklist = m.Checklist,
            FerramentaNome = m.FerramentaNome,
            FerramentaUrl = m.FerramentaUrl,
            Ligada = m.Ligada,
            Prompts = prompts.Where(p => p.ModeloId == m.Id).Select(Mapear).ToList()
        }).ToList();
    }

    /// <summary>
    /// Salva a lista inteira, na ordem recebida. Etapas personalizadas que não vierem são excluídas;
    /// as de fábrica só podem ser desligadas. Vídeos já criados não mudam.
    /// </summary>
    public async Task<List<StudioEtapaModeloDTO>> SalvarAsync(Guid usuarioId, List<StudioEtapaModeloDTO> lista)
    {
        var atuais = await ObterOuCriarAsync(usuarioId);
        if (!lista.Any(m => m.Ligada))
            throw new ArgumentException("Deixe ao menos uma etapa ligada.");

        var usados = new HashSet<Guid>();
        for (var k = 0; k < lista.Count; k++)
        {
            var dto = lista[k];
            if (!Enum.IsDefined(dto.Fase)) throw new ArgumentException($"Fase inválida na etapa \"{dto.Nome}\".");
            var url = StudioConfiguracaoService.Limpar(dto.FerramentaUrl);
            if (url is not null && !UrlWeb(url))
                throw new ArgumentException($"O link da etapa \"{dto.Nome}\" precisa começar com http:// ou https://.");

            StudioEtapaModelo m;
            if (dto.Id is { } id)
            {
                m = atuais.FirstOrDefault(x => x.Id == id)
                    ?? throw new ArgumentException($"Etapa com ID {id} não encontrada.");
                m.DtAtualizacao = DateTime.UtcNow;
            }
            else
            {
                m = new StudioEtapaModelo { UsuarioId = usuarioId, Tipo = StudioEtapaTipo.Personalizada };
                _context.StudioEtapaModelos.Add(m);
            }
            usados.Add(m.Id);

            m.Ordem = k + 1;
            m.Fase = dto.Fase;
            m.Nome = dto.Nome.Trim();
            m.Dica = StudioConfiguracaoService.Limpar(dto.Dica);
            m.Instrucoes = StudioConfiguracaoService.Limpar(dto.Instrucoes);
            m.Checklist = StudioConfiguracaoService.Limpar(dto.Checklist);
            m.FerramentaNome = StudioConfiguracaoService.Limpar(dto.FerramentaNome);
            m.FerramentaUrl = url;
            m.Ligada = dto.Ligada;
        }

        foreach (var m in atuais.Where(m => !usados.Contains(m.Id)))
        {
            if (m.Tipo != StudioEtapaTipo.Personalizada)
                throw new ArgumentException($"A etapa \"{m.Nome}\" não pode ser excluída, só desligada.");
            m.Ativo = false;
            m.DtAtualizacao = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return await ListarAsync(usuarioId);
    }

    /// <summary>Modelos ativos em ordem. No primeiro uso cria os de fábrica, com os prompts.</summary>
    public async Task<List<StudioEtapaModelo>> ObterOuCriarAsync(Guid usuarioId)
    {
        var modelos = await _context.StudioEtapaModelos.Where(m => m.UsuarioId == usuarioId).OrderBy(m => m.Ordem).ToListAsync();
        if (modelos.Count > 0) return modelos;

        foreach (var (e, k) in StudioModelosPadrao.Etapas.Select((e, k) => (e, k)))
        {
            var m = new StudioEtapaModelo
            {
                UsuarioId = usuarioId,
                Tipo = e.Tipo,
                Fase = e.Fase,
                Ordem = k + 1,
                Nome = e.Nome,
                Dica = e.Dica,
                Checklist = e.Checklist.Length == 0 ? null : string.Join('\n', e.Checklist),
                FerramentaNome = e.FerramentaNome,
                FerramentaUrl = e.FerramentaUrl
            };
            modelos.Add(m);
            _context.StudioEtapaModelos.Add(m);
            _context.StudioPrompts.AddRange(e.Prompts.Select((p, i) => new StudioPrompt
            {
                UsuarioId = usuarioId,
                ModeloId = m.Id,
                Titulo = p.Titulo,
                Texto = p.Texto.Trim(),
                Ordem = i + 1
            }));
        }
        await _context.SaveChangesAsync();
        return modelos;
    }

    // ── Prompts ─────────────────────────────────────────────────────────────

    public async Task<StudioPromptDTO> CriarPromptAsync(Guid usuarioId, StudioPromptSalvarDTO dto)
    {
        if (!await _context.StudioEtapaModelos.AnyAsync(m => m.Id == dto.ModeloId && m.UsuarioId == usuarioId))
            throw new ArgumentException("Etapa não encontrada no seu workflow.");

        var ultima = await _context.StudioPrompts
            .Where(p => p.UsuarioId == usuarioId && p.ModeloId == dto.ModeloId).MaxAsync(p => (int?)p.Ordem) ?? 0;
        var p = new StudioPrompt
        {
            UsuarioId = usuarioId,
            ModeloId = dto.ModeloId,
            Titulo = dto.Titulo.Trim(),
            Texto = dto.Texto.Trim(),
            Ordem = ultima + 1
        };
        _context.StudioPrompts.Add(p);
        await _context.SaveChangesAsync();
        return Mapear(p);
    }

    public async Task<StudioPromptDTO> AtualizarPromptAsync(Guid usuarioId, Guid id, StudioPromptSalvarDTO dto)
    {
        var p = await ObterPromptAsync(usuarioId, id);
        p.Titulo = dto.Titulo.Trim();
        p.Texto = dto.Texto.Trim();
        p.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return Mapear(p);
    }

    public async Task ExcluirPromptAsync(Guid usuarioId, Guid id)
    {
        var p = await ObterPromptAsync(usuarioId, id);
        p.Ativo = false;
        p.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    private async Task<StudioPrompt> ObterPromptAsync(Guid usuarioId, Guid id) =>
        await _context.StudioPrompts.FirstOrDefaultAsync(p => p.Id == id && p.UsuarioId == usuarioId)
        ?? throw new ArgumentException($"Prompt com ID {id} não encontrado.");

    public static bool UrlWeb(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == "http" || u.Scheme == "https");

    public static StudioPromptDTO Mapear(StudioPrompt p) => new() { Id = p.Id, ModeloId = p.ModeloId, Titulo = p.Titulo, Texto = p.Texto };
}
