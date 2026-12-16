using Cultiva.API.Application.Validators;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services;

/// <summary>
/// Serviço responsável por toda a lógica de negócio relacionada às empresas.
/// Acessa o banco de dados diretamente via CultivaDbContext, sem repositórios intermediários.
/// </summary>
public class EmpresaService
{
    private readonly CultivaDbContext _context;
    private readonly ILogger<EmpresaService> _logger;

    public EmpresaService(CultivaDbContext context, ILogger<EmpresaService> logger)
    {
        _context = context;
        _logger = logger;
    }

    // =========================================================================
    // CREATE
    // =========================================================================

    /// <summary>
    /// Cria uma nova empresa no sistema após validar os dados recebidos.
    /// </summary>
    /// <param name="empresa">Entidade Empresa já preenchida pelo controller.</param>
    /// <returns>A empresa recém-criada com o Id gerado.</returns>
    /// <exception cref="ArgumentException">
    /// Lançada se a razão social estiver vazia ou se o CNPJ já estiver cadastrado.
    /// </exception>
    public async Task<Empresa> CriarEmpresaAsync(Empresa empresa)
    {
        // Validação de campo obrigatório
        if (string.IsNullOrWhiteSpace(empresa.RazaoSocial))
            throw new ArgumentException("A razão social da empresa é obrigatória.");

        if (string.IsNullOrWhiteSpace(empresa.NomeFantasia))
            throw new ArgumentException("O nome fantasia da empresa é obrigatório.");

        // Validação de CNPJ duplicado — garante unicidade na base de dados
        if (!string.IsNullOrWhiteSpace(empresa.CNPJ))
        {
            var cnpjExistente = await _context.Empresas
                .AnyAsync(e => e.CNPJ == empresa.CNPJ && e.Ativo);

            if (cnpjExistente)
                throw new ArgumentException($"Já existe uma empresa ativa com o CNPJ {empresa.CNPJ}.");
        }

        _context.Empresas.Add(empresa);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Empresa criada com sucesso: {EmpresaId} - {RazaoSocial}", empresa.Id, empresa.RazaoSocial);

        return empresa;
    }

    // =========================================================================
    // UPDATE
    // =========================================================================

    /// <summary>
    /// Atualiza os dados de uma empresa existente.
    /// Apenas os campos não nulos do objeto <paramref name="empresaAtualizada"/> serão aplicados,
    /// preservando os dados anteriores para campos omitidos.
    /// </summary>
    /// <param name="id">ID da empresa a ser atualizada.</param>
    /// <param name="empresaAtualizada">Objeto com os novos valores.</param>
    /// <returns>A empresa com os dados atualizados.</returns>
    /// <exception cref="ArgumentException">
    /// Lançada se a empresa não for encontrada ou se o CNPJ informado já pertencer a outra empresa.
    /// </exception>
    public async Task<Empresa> AtualizarEmpresaAsync(Guid id, Empresa empresaAtualizada)
    {
        var empresaExistente = await _context.Empresas
            .Include(e => e.Usuarios)
            .Include(e => e.Projetos)
            .FirstOrDefaultAsync(e => e.Id == id && e.Ativo);

        if (empresaExistente == null)
            throw new ArgumentException($"Empresa com ID {id} não encontrada.");

        // Verifica se o novo CNPJ já está em uso por OUTRA empresa
        if (!string.IsNullOrWhiteSpace(empresaAtualizada.CNPJ) && empresaAtualizada.CNPJ != empresaExistente.CNPJ)
        {
            var cnpjEmUso = await _context.Empresas
                .AnyAsync(e => e.CNPJ == empresaAtualizada.CNPJ && e.Id != id && e.Ativo);

            if (cnpjEmUso)
                throw new ArgumentException($"O CNPJ {empresaAtualizada.CNPJ} já está em uso por outra empresa.");
        }

        // Atualiza apenas os campos fornecidos (padrão PATCH parcial via PUT)
        if (!string.IsNullOrWhiteSpace(empresaAtualizada.RazaoSocial))
            empresaExistente.RazaoSocial = empresaAtualizada.RazaoSocial;

        if (!string.IsNullOrWhiteSpace(empresaAtualizada.NomeFantasia))
            empresaExistente.NomeFantasia = empresaAtualizada.NomeFantasia;

        if (empresaAtualizada.TipoEmpresa != default)
            empresaExistente.TipoEmpresa = empresaAtualizada.TipoEmpresa;

        if (empresaAtualizada.TelefoneComercial != null)
            empresaExistente.TelefoneComercial = empresaAtualizada.TelefoneComercial;

        if (empresaAtualizada.Whatsapp != null)
            empresaExistente.Whatsapp = empresaAtualizada.Whatsapp;

        if (empresaAtualizada.InscricaoEstadual != null)
            empresaExistente.InscricaoEstadual = empresaAtualizada.InscricaoEstadual;

        if (empresaAtualizada.DtConstituicao.HasValue)
            empresaExistente.DtConstituicao = empresaAtualizada.DtConstituicao;

        if (empresaAtualizada.Observacao != null)
            empresaExistente.Observacao = empresaAtualizada.Observacao;

        if (empresaAtualizada.Email != null)
            empresaExistente.Email = empresaAtualizada.Email;

        if (empresaAtualizada.Site != null)
            empresaExistente.Site = empresaAtualizada.Site;

        if (empresaAtualizada.Instagram != null)
            empresaExistente.Instagram = empresaAtualizada.Instagram;

        if (empresaAtualizada.Facebook != null)
            empresaExistente.Facebook = empresaAtualizada.Facebook;

        if (empresaAtualizada.Linkedin != null)
            empresaExistente.Linkedin = empresaAtualizada.Linkedin;

        if (empresaAtualizada.TikTok != null)
            empresaExistente.TikTok = empresaAtualizada.TikTok;

        // Atualiza o timestamp de modificação
        empresaExistente.DtAtualizacao = DateTime.UtcNow;

        _context.Empresas.Update(empresaExistente);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Empresa atualizada com sucesso: {EmpresaId}", id);

        return empresaExistente;
    }

    /// <summary>
    /// Atualiza o CNPJ separadamente por ser um campo crítico e sensível,
    /// garantindo que a empresa exista antes da alteração.
    /// </summary>
    /// <param name="id">ID da empresa a ser atualizada.</param>
    /// <returns>True se a remoção foi bem-sucedida.</returns>
    /// <exception cref="ArgumentException">
    /// Lançada se a empresa não for encontrada
    /// </exception>
    public async Task<bool> AtualizarCNPJAsync(Guid id, string cnpj)
    {
        var validator = new CnpjValidationAttribute();

        if (string.IsNullOrWhiteSpace(cnpj) || !validator.IsValid(cnpj))
            throw new ArgumentException(validator.ErrorMessage);

        // Guarda só letras e dígitos (sem pontuação)
        cnpj = new string(cnpj.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

        var empresa = await _context.Empresas.FirstOrDefaultAsync(e => e.Id == id);

        if (empresa == null)
            throw new ArgumentException($"Empresa com ID {id} não encontrada.");

        var cnpjEmUso = await _context.Empresas
            .AnyAsync(e => e.CNPJ == cnpj && e.Id != id && e.Ativo);

        if (cnpjEmUso)
            throw new ArgumentException($"O CNPJ {cnpj} já está em uso por outra empresa.");

        empresa.CNPJ = cnpj;
        empresa.DtAtualizacao = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("CNPJ da empresa {EmpresaId} atualizado.", id);

        return true;
    }

    // =========================================================================
    // READ
    // =========================================================================

    /// <summary>
    /// Obtém uma empresa pelo seu ID, incluindo contagens de relacionamentos.
    /// </summary>
    /// <param name="id">ID da empresa.</param>
    /// <returns>A empresa encontrada, ou null se não existir.</returns>
    public async Task<Empresa?> ObterEmpresaPorIdAsync(Guid id)
    {
        // Carrega os relacionamentos necessários para exibir contagens no DTO
        return await _context.Empresas
            .Include(e => e.Usuarios)
            .Include(e => e.Projetos)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    /// <summary>
    /// Obtém uma empresa pelo seu CNPJ.
    /// </summary>
    /// <param name="cnpj">CNPJ (apenas dígitos).</param>
    /// <returns>A empresa encontrada, ou null se não existir.</returns>
    public async Task<Empresa?> ObterEmpresaPorCnpjAsync(string cnpj)
    {
        return await _context.Empresas
            .Include(e => e.Usuarios)
            .Include(e => e.Projetos)
            .FirstOrDefaultAsync(e => e.CNPJ == cnpj);
    }

    /// <summary>
    /// Pesquisa empresas com base em critérios opcionais.
    /// Todos os parâmetros são opcionais — se nenhum for informado, retorna todas as empresas ativas.
    /// </summary>
    /// <param name="razaoSocial">Filtro parcial pelo nome da razão social.</param>
    /// <param name="nomeFantasia">Filtro parcial pelo nome fantasia.</param>
    /// <param name="cnpj">Filtro exato pelo CNPJ.</param>
    /// <param name="tipoEmpresa">Filtro exato pelo tipo da empresa.</param>
    /// <param name="apenasAtivas">Se true, retorna apenas empresas ativas. Padrão: true.</param>
    /// <returns>Lista de empresas que correspondem aos critérios informados.</returns>
    public async Task<IEnumerable<Empresa>> PesquisarEmpresasAsync(
        string? razaoSocial = null,
        string? nomeFantasia = null,
        string? cnpj = null,
        TipoEmpresa? tipoEmpresa = null,
        bool apenasAtivas = true)
    {
        // Começa com a query base; os filtros são encadeados conforme necessário
        IQueryable<Empresa> query = _context.Empresas
            .Include(e => e.Usuarios)
            .Include(e => e.Projetos);

        // Filtra somente empresas ativas quando solicitado
        if (apenasAtivas)
            query = query.Where(e => e.Ativo);

        if (!string.IsNullOrWhiteSpace(razaoSocial))
            query = query.Where(e => e.RazaoSocial.Contains(razaoSocial));

        if (!string.IsNullOrWhiteSpace(nomeFantasia))
            query = query.Where(e => e.NomeFantasia.Contains(nomeFantasia));

        if (!string.IsNullOrWhiteSpace(cnpj))
            query = query.Where(e => e.CNPJ == cnpj);

        // Correção do padrão identificado em ProjetoService:
        // o operador correto para "aplicar o filtro quando o valor foi fornecido" é HasValue == true
        if (tipoEmpresa.HasValue)
            query = query.Where(e => e.TipoEmpresa == tipoEmpresa.Value);

        return await query
            .OrderBy(e => e.RazaoSocial)
            .ToListAsync();
    }

    // =========================================================================
    // DELETE / ATIVAR / DESATIVAR
    // =========================================================================

    /// <summary>
    /// Ativa ou desativa uma empresa (soft delete).
    /// A empresa não é removida fisicamente do banco de dados.
    /// </summary>
    /// <param name="id">ID da empresa.</param>
    /// <param name="ativo">True para ativar, False para desativar.</param>
    /// <returns>True se a operação foi bem-sucedida.</returns>
    /// <exception cref="ArgumentException">
    /// Lançada se a empresa não for encontrada ou se houver projetos ativos
    /// impedindo a desativação.
    /// </exception>
    public async Task<bool> AtivarDesativarEmpresaAsync(Guid id, bool ativo)
    {
        // Inclui projetos para verificar a regra de negócio de desativação
        var empresa = await _context.Empresas
            .Include(e => e.Projetos)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (empresa == null)
            throw new ArgumentException($"Empresa com ID {id} não encontrada.");

        // Regra de negócio: não permite desativar uma empresa com projetos ativos
        if (!ativo && !empresa.PodeSerDesativada())
        {
            throw new ArgumentException(
                $"A empresa '{empresa.RazaoSocial}' possui projetos ativos e não pode ser desativada.");
        }

        empresa.Ativo = ativo;
        empresa.DtAtualizacao = DateTime.UtcNow;

        _context.Empresas.Update(empresa);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Empresa {EmpresaId} {Acao} com sucesso.",
            id, ativo ? "ativada" : "desativada");

        return true;
    }

    /// <summary>
    /// Remove permanentemente uma empresa do banco de dados (hard delete).
    /// Use com cautela — prefira AtivarDesativarEmpresaAsync para soft delete.
    /// </summary>
    /// <param name="id">ID da empresa a ser removida.</param>
    /// <returns>True se a remoção foi bem-sucedida.</returns>
    /// <exception cref="ArgumentException">
    /// Lançada se a empresa não for encontrada ou possuir projetos ativos.
    /// </exception>
    public async Task<bool> DeletarEmpresaAsync(Guid id)
    {
        var empresa = await _context.Empresas
            .Include(e => e.Projetos)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (empresa == null)
            throw new ArgumentException($"Empresa com ID {id} não encontrada.");

        if (empresa.PossuiProjetosAtivos())
        {
            throw new ArgumentException(
                $"A empresa '{empresa.RazaoSocial}' possui projetos ativos e não pode ser excluída.");
        }

        _context.Empresas.Remove(empresa);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Empresa {EmpresaId} removida permanentemente.", id);

        return true;
    }
}
