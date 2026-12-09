using Cultiva.API.Application.DTOs.RedesSociais;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Entities.RedesSociais;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.RedesSociais;

public class PostagemRedeSocialService
{
    private readonly CultivaDbContext _context;
    private readonly ILogger<PostagemRedeSocialService> _logger;

    public PostagemRedeSocialService(
        CultivaDbContext context,
        ILogger<PostagemRedeSocialService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PostagemRedeSocial> CriarPostagemAsync(PostagemRedeSocial postagem)
    {
        if (string.IsNullOrWhiteSpace(postagem.Titulo))
        {
            throw new ArgumentException("O título da postagem é obrigatório.");
        }

        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == postagem.UsuarioResponsavelId && u.Ativo);
        if (usuario == null)
        {
            throw new ArgumentException($"Usuário responsável com ID {postagem.UsuarioResponsavelId} não encontrado.");
        }

        if (postagem.ProjetoId.HasValue)
        {
            var projeto = await _context.Projetos.FirstOrDefaultAsync(p => p.Id == postagem.ProjetoId.Value && p.Ativo);
            if (projeto == null)
            {
                throw new ArgumentException($"Projeto com ID {postagem.ProjetoId.Value} não encontrado.");
            }
        }

        _context.PostagensRedeSocial.Add(postagem);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Postagem de rede social criada com sucesso: {PostagemId}", postagem.Id);

        return postagem;
    }

    public async Task<PostagemRedeSocial> AtualizarPostagemAsync(Guid id, PostagemRedeSocial postagemAtualizada)
    {
        var postagemExistente = await _context.Set<PostagemRedeSocial>()
            .FirstOrDefaultAsync(p => p.Id == id && p.Ativo);

        if (postagemExistente == null)
        {
            throw new ArgumentException($"Postagem com ID {id} não encontrada.");
        }

        //Removido para que seja possível atualizar a postagem mesmo que ela esteja em um status que normalmente não permitiria edição.
        //if (!postagemExistente.PodeSerEditada())
        //{
        //    throw new ArgumentException($"Postagem com ID {id} não pode ser editada no status atual ({postagemExistente.Status}).");
        //}

        postagemExistente.DtPublicacao = postagemAtualizada.DtPublicacao;
        postagemExistente.RedeSocial = postagemAtualizada.RedeSocial;
        postagemExistente.FormatoDaPostagem = postagemAtualizada.FormatoDaPostagem;
        postagemExistente.Titulo = postagemAtualizada.Titulo;
        postagemExistente.ObjetivoDaPostagem = postagemAtualizada.ObjetivoDaPostagem;
        postagemExistente.TemaPauta = postagemAtualizada.TemaPauta;
        postagemExistente.ProjetoId = postagemAtualizada.ProjetoId;
        postagemExistente.Link = postagemAtualizada.Link;
        postagemExistente.CTA = postagemAtualizada.CTA;
        postagemExistente.Legenda = postagemAtualizada.Legenda;

        if (postagemAtualizada.Status != default)
        {
            postagemExistente.Status = postagemAtualizada.Status;
        }

        postagemExistente.DtAtualizacao = DateTime.UtcNow;

        _context.PostagensRedeSocial.Update(postagemExistente);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Postagem de rede social atualizada com sucesso: {PostagemId}", id);

        return postagemExistente;
    }

    public async Task<PostagemRedeSocial?> ObterPostagemPorIdAsync(Guid id)
    {
        return await _context.PostagensRedeSocial
            .Include(p => p.Projeto)
            .FirstOrDefaultAsync(p => p.Id == id && p.Ativo);
    }

    public async Task<IEnumerable<PostagemRedeSocial>> PesquisarPostagensAsync(
        Guid? projetoId = null,
        RedeSocial? redeSocial = null,
        StatusPostagem? status = null,
        FormatoPostagem? formatoDaPostagem = null,
        DateTime? dtInicio = null,
        DateTime? dtFim = null,
        IQueryable<Guid>? projetosVisiveisIds = null)
    {
        IQueryable<PostagemRedeSocial> query = _context.PostagensRedeSocial
            .Include(p => p.Projeto);

        // Usuário comum: só postagens dos projetos que ele enxerga.
        // (null = administrador, que vê todas, inclusive as sem projeto)
        if (projetosVisiveisIds != null)
        {
            query = query.Where(p => p.ProjetoId.HasValue && projetosVisiveisIds.Contains(p.ProjetoId.Value));
        }

        if (projetoId.HasValue)
        {
            query = query.Where(p => p.ProjetoId == projetoId.Value);
        }

        if (redeSocial.HasValue)
        {
            query = query.Where(p => p.RedeSocial == redeSocial.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        if (formatoDaPostagem.HasValue)
        {
            query = query.Where(p => p.FormatoDaPostagem == formatoDaPostagem.Value);
        }

        if (dtInicio.HasValue)
        {
            query = query.Where(p => p.DtPublicacao >= dtInicio.Value);
        }

        if (dtFim.HasValue)
        {
            query = query.Where(p => p.DtPublicacao <= dtFim.Value);
        }

        return await query.OrderBy(p => p.DtPublicacao).ToListAsync();
    }

    public async Task<bool> DeletarPostagemAsync(Guid id)
    {
        var postagem = await _context.PostagensRedeSocial
            .FirstOrDefaultAsync(p => p.Id == id && p.Ativo);

        if (postagem == null)
        {
            throw new ArgumentException($"Postagem com ID {id} não encontrada.");
        }

        postagem.Ativo = false;
        postagem.DtAtualizacao = DateTime.UtcNow;

        _context.PostagensRedeSocial.Update(postagem);
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> AlterarStatusPostagemAsync(Guid id, StatusPostagem novoStatus)
    {
        var postagem = await _context.PostagensRedeSocial
            .FirstOrDefaultAsync(p => p.Id == id && p.Ativo);

        if (postagem == null)
        {
            throw new ArgumentException($"Postagem com ID {id} não encontrada.");
        }

        postagem.Status = novoStatus;
        postagem.DtAtualizacao = DateTime.UtcNow;

        _context.PostagensRedeSocial.Update(postagem);
        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Ativa ou desativa (exclusão lógica) uma postagem.
    /// </summary>
    /// <exception cref="ArgumentException">Lançada se a postagem não for encontrada.</exception>
    public async Task<bool> AtivarDesativarPostagemAsync(Guid id, bool value)
    {
        var postagem = await _context.Set<PostagemRedeSocial>().FirstOrDefaultAsync(p => p.Id == id);

        if (postagem == null)
        {
            throw new ArgumentException($"Postagem com ID {id} não encontrada.");
        }

        postagem.Ativo = value;
        postagem.DtAtualizacao = DateTime.UtcNow;

        _context.PostagensRedeSocial.Update(postagem);
        await _context.SaveChangesAsync();

        return true;
    }
}
