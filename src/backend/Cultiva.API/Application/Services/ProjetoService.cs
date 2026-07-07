using Cultiva.API.Application.DTOs.Auth;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services;

public class ProjetoService
{
    private readonly CultivaDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ProjetoService> _logger;

    public ProjetoService(
        CultivaDbContext context,
        IConfiguration configuration,
        ILogger<ProjetoService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Cria um novo projeto no sistema.
    /// </summary>
    /// <param name="projetoDto">Dados do projeto a ser criado.</param>
    /// <returns>O DTO do projeto criado.</returns>
    /// <exception cref="ArgumentException">Lançada se a empresa ou o proprietário não forem encontrados.</exception>
    public async Task<Projeto> CriarProjetoAsync(Projeto projeto)
    {
        // Validações básicas
        if (string.IsNullOrWhiteSpace(projeto.Titulo))
        {
            throw new ArgumentException("O título do projeto é obrigatório.");
        }

        // Verificar se a Empresa existe
        var empresa = await _context.Empresas.FirstOrDefaultAsync(e => e.Id == projeto.EmpresaId && e.Ativo);
        if (empresa == null)
        {
            throw new ArgumentException($"Empresa com ID {projeto.EmpresaId} não encontrada.");
        }

        // Verificar se o Proprietário (Usuário) existe
        var proprietario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == projeto.UsuarioId && u.Ativo);
        if (proprietario == null)
        {
            throw new ArgumentException($"Proprietário (Usuário) com ID {projeto.UsuarioId} não encontrado.");
        }

        _context.Projetos.Add(projeto);
        await _context.SaveChangesAsync();

        return projeto;
    }

    /// <summary>
    /// Obtém um projeto pelo seu ID.
    /// </summary>
    /// <param name="projetoId">ID do projeto.</param>
    /// <returns>O projeto encontrado, ou null se não existir.</returns>
    public async Task<Projeto?> ObterProjetoPorIdAsync(Guid projetoId)
    {
        return await _context.Projetos.FindAsync(projetoId);
    }

    /// <summary>
    /// Obtém um projeto pelo seu ID.
    /// </summary>
    /// <param name="NumeroSALIC">Número SALIC do projeto.</param>
    /// <returns>O projeto encontrado, ou null se não existir.</returns>
    public async Task<Projeto?> ObterProjetoPorSALICAsync(string salic)
    {
        return await _context.Projetos.FindAsync(salic);
    }

    /// <summary>
    /// Obtém um projeto pelo seu ID.
    /// </summary>
    /// <param name="titulo">Título do projeto para pesquisa (exato).</param>
    /// <returns>O projeto encontrado, ou null se não existir.</returns>
    public async Task<Projeto?> ObterProjetoPorTituloAsync(string titulo)
    {
        return await _context.Projetos.FindAsync(titulo);
    }

    /// <summary>
    /// Exclui (marca como inativo) um projeto pelo seu ID.
    /// </summary>
    /// <param name="projetoId">ID do projeto a ser excluído.</param>
    /// <returns>True se o projeto foi excluído com sucesso, False caso contrário.</returns>
    /// <exception cref="ArgumentException">Lançada se o projeto não for encontrado.</exception>
    public async Task<bool> DeletarProjetoAsync(Guid projetoId)
    {
        var projeto = await _context.Projetos.FirstOrDefaultAsync(p => p.Id == projetoId && p.Ativo);

        if (projeto == null)
        {
            throw new ArgumentException($"Projeto com ID {projetoId} não encontrado.");
        }

        projeto.Ativo = false;
        projeto.DtAtualizacao = DateTime.UtcNow;

        _context.Projetos.Update(projeto);
        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Pesquisa usuários com base em critérios fornecidos.
    /// </summary>
    /// <param name="resumo">Resumo do projeto para pesquisa (parcial).</param>
    /// <param name="segmento">Segmento do projeto para pesquisa (exato).</param>
    /// <param name="titulo">Título do projeto para pesquisa (parcial).</param>
    /// <param name="status">Status dos projetos para pesquisa (exato).</param>
    /// <param name="usuario">Lista os projetos do usuário para pesquisa (exato).</param>
    /// <param name="empresa">Lista os projetos da empresa para pesquisa (exato).</param>
    /// <returns>Uma lista de usuários que correspondem aos critérios.</returns>
    public async Task<IEnumerable<Projeto>> PesquisarProjetosAsync(
        string? resumo = null,
        Segmento? segmento = null,
        string? titulo = null,
        ProjetoStatus? status = null,
        Guid? usuario = null,
        Guid? empresa = null)
    {
        IQueryable<Projeto> query = _context.Projetos;

        if (!string.IsNullOrWhiteSpace(resumo))
        {
            query = query.Where(p => p.Resumo.Contains(resumo));
        }

        if (!segmento.HasValue)
        {
            query = query.Where(p => p.Segmento == segmento.Value);
        }

        if (!string.IsNullOrWhiteSpace(titulo))
        {
            query = query.Where(p => p.Titulo.Contains(titulo));
        }

        if (!status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        if (!usuario.HasValue)
        {
            query = query.Where(p => p.UsuarioId == usuario);
        }

        if (!empresa.HasValue)
        {
            query = query.Where(p => p.EmpresaId == empresa);
        }

        return await query.ToListAsync();
    }
}
