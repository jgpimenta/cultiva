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

        var projeto = await _context.Projetos.FirstOrDefaultAsync(p => p.Id == postagem.ProjetoId && p.Ativo);
        if (projeto == null)
        {
            throw new ArgumentException($"Projeto com ID {postagem.ProjetoId} não encontrado.");
        }

        _context.PostagensRedeSocial.Add(postagem);
        await _context.SaveChangesAsync();

        return postagem;
    }

    public async Task<PostagemRedeSocial> AtualizarPostagemAsync(Guid id, PostagemRedeSocial postagemAtualizada)
    {
        var postagemExistente = await _context.PostagensRedeSocial
            .FirstOrDefaultAsync(p => p.Id == id && p.Ativo);

        if (postagemExistente == null)
        {
            throw new ArgumentException($"Postagem com ID {id} não encontrada.");
        }

        if (!postagemExistente.PodeSerEditada())
        {
            throw new ArgumentException($"Postagem com ID {id} não pode ser editada no status atual ({postagemExistente.Status}).");
        }

        postagemExistente.RedeSocial = postagemAtualizada.RedeSocial;
        postagemExistente.DtPublicacao = postagemAtualizada.DtPublicacao;
        postagemExistente.TipoConteudo = postagemAtualizada.TipoConteudo;
        postagemExistente.Titulo = postagemAtualizada.Titulo;
        postagemExistente.Descricao = postagemAtualizada.Descricao;

        if (postagemAtualizada.Status != default)
        {
            postagemExistente.Status = postagemAtualizada.Status;
        }

        postagemExistente.DtAtualizacao = DateTime.UtcNow;

        _context.PostagensRedeSocial.Update(postagemExistente);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Postagem atualizada com sucesso: {PostagemId}", id);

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
        TipoConteudoPostagem? tipoConteudo = null,
        DateTime? dtInicio = null,
        DateTime? dtFim = null)
    {
        IQueryable<PostagemRedeSocial> query = _context.PostagensRedeSocial
            .Include(p => p.Projeto);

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

        if (tipoConteudo.HasValue)
        {
            query = query.Where(p => p.TipoConteudo == tipoConteudo.Value);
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
}
