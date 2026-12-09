using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services;

/// <summary>
/// Regras de acesso aos projetos (e, por tabela, às postagens de cada projeto).
///
/// - Administrador: vê e faz tudo, em todos os projetos.
/// - Demais usuários: só enxergam os projetos que criaram (Proprietário) ou em que foram
///   adicionados. O que podem fazer depende da função no projeto:
///     Proprietário → tudo, inclusive excluir o projeto;
///     Gestor       → edita o projeto, gerencia a equipe e as postagens;
///     Colaborador  → vê o projeto, cria e edita postagens;
///     Visualizador → só vê.
/// </summary>
public class AcessoProjetoService
{
    private readonly CultivaDbContext _context;

    public AcessoProjetoService(CultivaDbContext context)
    {
        _context = context;
    }

    /// <summary>Projetos que o usuário pode ver.</summary>
    public IQueryable<Projeto> ProjetosVisiveis(Guid usuarioId, bool administrador)
    {
        var query = _context.Projetos.AsQueryable();

        if (administrador)
        {
            return query;
        }

        return query.Where(p => p.UsuarioId == usuarioId
                             || p.UsuariosDoProjeto.Any(pu => pu.UsuarioId == usuarioId));
    }

    /// <summary>
    /// Função do usuário no projeto, ou null se ele não tiver acesso (ou o projeto não existir).
    /// O administrador e quem criou o projeto contam como Proprietário.
    /// </summary>
    public async Task<FuncaoNoProjeto?> ObterFuncaoAsync(Guid projetoId, Guid usuarioId, bool administrador)
    {
        var projeto = await _context.Projetos
            .AsNoTracking()
            .Where(p => p.Id == projetoId)
            .Select(p => new
            {
                p.UsuarioId,
                Funcao = p.UsuariosDoProjeto
                    .Where(pu => pu.UsuarioId == usuarioId)
                    .Select(pu => (FuncaoNoProjeto?)pu.Role)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync();

        if (projeto is null)
        {
            return null;
        }

        if (administrador || projeto.UsuarioId == usuarioId)
        {
            return FuncaoNoProjeto.Proprietario;
        }

        return projeto.Funcao;
    }

    /// <summary>Funções de todos os projetos visíveis, para montar a lista de uma vez.</summary>
    public async Task<Dictionary<Guid, FuncaoNoProjeto>> ObterFuncoesAsync(IEnumerable<Guid> projetoIds, Guid usuarioId, bool administrador)
    {
        var ids = projetoIds.Distinct().ToList();

        if (administrador)
        {
            return ids.ToDictionary(id => id, _ => FuncaoNoProjeto.Proprietario);
        }

        var dados = await _context.Projetos
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new
            {
                p.Id,
                p.UsuarioId,
                Funcao = p.UsuariosDoProjeto
                    .Where(pu => pu.UsuarioId == usuarioId)
                    .Select(pu => (FuncaoNoProjeto?)pu.Role)
                    .FirstOrDefault()
            })
            .ToListAsync();

        var resultado = new Dictionary<Guid, FuncaoNoProjeto>();
        foreach (var p in dados)
        {
            if (p.UsuarioId == usuarioId)
            {
                resultado[p.Id] = FuncaoNoProjeto.Proprietario;
            }
            else if (p.Funcao.HasValue)
            {
                resultado[p.Id] = p.Funcao.Value;
            }
        }

        return resultado;
    }

    // ─── O que cada função pode fazer ─────────────────────────────────────────

    public static bool PodeVer(FuncaoNoProjeto? funcao) => funcao.HasValue;

    public static bool PodeEditarProjeto(FuncaoNoProjeto? funcao)
        => funcao is FuncaoNoProjeto.Proprietario or FuncaoNoProjeto.Gestor;

    public static bool PodeGerenciarEquipe(FuncaoNoProjeto? funcao)
        => funcao is FuncaoNoProjeto.Proprietario or FuncaoNoProjeto.Gestor;

    public static bool PodeExcluirProjeto(FuncaoNoProjeto? funcao)
        => funcao is FuncaoNoProjeto.Proprietario;

    public static bool PodeEditarPostagens(FuncaoNoProjeto? funcao)
        => funcao is FuncaoNoProjeto.Proprietario or FuncaoNoProjeto.Gestor or FuncaoNoProjeto.Colaborador;

    public static bool PodeExcluirPostagens(FuncaoNoProjeto? funcao)
        => funcao is FuncaoNoProjeto.Proprietario or FuncaoNoProjeto.Gestor;
}
