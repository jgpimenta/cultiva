using Cultiva.API.Application.DTOs;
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
    /// Atualiza um projeto existente.
    /// </summary>
    /// <param name="id">ID do projeto a ser atualizado.</param>
    /// <param name="projetoDto">Dados atualizados do projeto.</param>
    /// <param name="usuarioResponsavelId">ID do usuário que está realizando a atualização (para histórico de status).</param>
    /// <returns>O DTO do projeto atualizado.</returns>
    /// <exception cref="ArgumentException">Lançada se o projeto não for encontrado ou não puder ser editado.</exception>
    public async Task<Projeto> AtualizarProjetoAsync(Guid id, Projeto projetoAtualizado, Guid usuarioResponsavelId)
    {
        var projetoExistente = await _context.Projetos
                                    .Include(p => p.HistoricoDoStatus) // Necessário para AlterarStatus
                                    .FirstOrDefaultAsync(p => p.Id == id && p.Ativo);

        if (projetoExistente == null)
        {
            throw new ArgumentException($"Projeto com ID {id} não encontrado.");
        }

        if (!projetoExistente.PodeSerEditado())
        {
            throw new ArgumentException($"Projeto com ID {id} não pode ser editado no status atual ({projetoAtualizado.Status}).");
        }

        if (projetoAtualizado.Titulo != null) projetoExistente.Titulo = projetoAtualizado.Titulo;
        if (projetoAtualizado.Descricao != null) projetoExistente.Descricao = projetoAtualizado.Descricao;
        if (projetoAtualizado.NumeroSalic != null) projetoExistente.NumeroSalic = projetoAtualizado.NumeroSalic;
        if (projetoAtualizado.Resumo != null) projetoExistente.Resumo = projetoAtualizado.Resumo;
        if (projetoAtualizado.Modalidades != null) projetoExistente.Modalidades = projetoAtualizado.Modalidades;
        if (projetoAtualizado.Objetivo != null) projetoExistente.Objetivo = projetoAtualizado.Objetivo;
        if (projetoAtualizado.Justificativa != null) projetoExistente.Justificativa = projetoAtualizado.Justificativa;
        if (projetoAtualizado.Metodologia != null) projetoExistente.Metodologia = projetoAtualizado.Metodologia;
        if (projetoAtualizado.DtPrevistaInicio != null) projetoExistente.DtPrevistaInicio = projetoAtualizado.DtPrevistaInicio;
        if (projetoAtualizado.DtPrevistaFim != null) projetoExistente.DtPrevistaFim = projetoAtualizado.DtPrevistaFim;
        if (projetoAtualizado.DtAprovacao != null) projetoExistente.DtAprovacao = projetoAtualizado.DtAprovacao;
        if (projetoAtualizado.PublicoEstimado != null) projetoExistente.PublicoEstimado = projetoAtualizado.PublicoEstimado;
        if (projetoAtualizado.ResumoIA != null) projetoExistente.ResumoIA = projetoAtualizado.ResumoIA;
        if (projetoAtualizado.Segmento != null) projetoExistente.Segmento = projetoAtualizado.Segmento;
        if (projetoAtualizado.Prioridade.HasValue) projetoExistente.Prioridade = projetoAtualizado.Prioridade.Value;

        // Altera o status se for diferente
        //if (projetoAtualizado.Status.HasValue && projetoExistente.Status != projetoAtualizado.Status.Value)
        //{
        //    projetoExistente.AlterarStatus(projetoAtualizado.Status.Value, usuarioResponsavelId, $"Status alterado via atualização do projeto.");
        //}

        _context.Projetos.Update(projetoExistente);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Projeto atualizado com sucesso: {projetoId}", id);

        return projetoExistente;
    }

    /// <summary>
    /// Obtém um projeto pelo seu ID.
    /// </summary>
    /// <param name="projetoId">ID do projeto.</param>
    /// <returns>O projeto encontrado, ou null se não existir.</returns>
    public async Task<Projeto?> ObterProjetoPorIdAsync(Guid projetoId)
    {
        return await _context.Projetos
            .Include(p => p.Proprietario)
            .Include(p => p.UsuariosDoProjeto).ThenInclude(pu => pu.Usuario)
            .FirstOrDefaultAsync(p => p.Id == projetoId);
    }

    /// <summary>
    /// Obtém um projeto pelo seu ID.
    /// </summary>
    /// <param name="NumeroSALIC">Número SALIC do projeto.</param>
    /// <returns>O projeto encontrado, ou null se não existir.</returns>
    public async Task<Projeto?> ObterProjetoPorSalicAsync(string salic)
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
    /// <param name="projetoId">ID do projeto a ser atualizado.</param>
    /// <returns>True se o projeto foi atualizado com sucesso, False caso contrário.</returns>
    /// <exception cref="ArgumentException">Lançada se o projeto não for encontrado.</exception>
    public async Task<bool> AtivarDesativarProjetoAsync(Guid projetoId, bool value)
    {
        var projeto = await _context.Projetos.FirstOrDefaultAsync(p => p.Id == projetoId);

        if (projeto == null)
        {
            throw new ArgumentException($"Projeto com ID {projetoId} não encontrado.");
        }

        projeto.Ativo = value;
        projeto.DtAtualizacao = DateTime.UtcNow;

        _context.Projetos.Update(projeto);
        await _context.SaveChangesAsync();
        return true;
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
        TipoSegmento? segmento = null,
        string? titulo = null,
        ProjetoStatus? status = null,
        Guid? usuario = null,
        Guid? empresa = null,
        IQueryable<Projeto>? projetosVisiveis = null)
    {
        IQueryable<Projeto> query = projetosVisiveis ?? _context.Projetos.AsQueryable();

        if (!string.IsNullOrWhiteSpace(resumo))
        {
            query = query.Where(p => p.Resumo != null && p.Resumo.Contains(resumo));
        }

        if (segmento.HasValue)
        {
            query = query.Where(p => p.Segmento == segmento.Value);
        }

        if (!string.IsNullOrWhiteSpace(titulo))
        {
            query = query.Where(p => p.Titulo != null && p.Titulo.Contains(titulo));
        }

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        if (usuario.HasValue)
        {
            query = query.Where(p => p.UsuarioId == usuario.Value);
        }

        if (empresa.HasValue)
        {
            query = query.Where(p => p.EmpresaId == empresa.Value);
        }

        return await query.ToListAsync();
    }

    /// <summary>
    /// Altera o status de um projeto.
    /// </summary>
    /// <param name="projetoId">ID do projeto.</param>
    /// <param name="novoStatus">O novo status.</param>
    /// <param name="usuarioResponsavelId">ID do usuário que está alterando o status.</param>
    /// <param name="observacao">Observação opcional para o histórico.</param>
    /// <returns>O DTO do projeto com o status atualizado.</returns>
    /// <exception cref="ArgumentException">Lançada se o projeto não for atualizado o status.</exception>
    public async Task<bool> AlterarStatusProjetoAsync(Guid projetoId, ProjetoStatus novoStatus, Guid usuarioAtualId, string? observacao = null)
    {
        try
        {
            var projeto = await _context.Projetos
                                        .Include(p => p.HistoricoDoStatus)
                                        .FirstOrDefaultAsync(p => p.Id == projetoId && p.Ativo);

            if (projeto == null)
                throw new ArgumentException($"Projeto com ID {projetoId} não encontrado.");

            var usuario = await _context.Usuarios
                            .FirstOrDefaultAsync(u => u.Id == usuarioAtualId);

            if (usuario == null)
                throw new ArgumentException($"Usuário com ID {usuarioAtualId} não encontrado.");

            bool podeAlterarLivremente = usuario.TipoUsuario == TipoUsuario.Administrador || usuario.TipoUsuario == TipoUsuario.Gestor;

            if (!podeAlterarLivremente)
            {
                if (projeto.Status.HasValue)
                {
                    if (!EhTransicaoPermitida(projeto.Status.Value, novoStatus))
                    {
                        throw new InvalidOperationException(
                            $"Não é permitido alterar o status de '{projeto.Status}' diretamente para '{novoStatus}'. " +
                            "Apenas o status anterior ou posterior podem ser aplicados, a não ser que o usuário seja Administrador ou Gestor.");
                    }
                }
                // se projeto.Status for null, permitir ou tratar conforme regra de negócio
            }

            projeto.AlterarStatus(novoStatus, usuarioAtualId, observacao);
            projeto.DtAtualizacao = DateTime.UtcNow;

            _context.Projetos.Update(projeto);
            await _context.SaveChangesAsync();

            return true;
        }
        catch (ArgumentException ex)
        {
            _logger.LogError(ex, "Erro ao alterar status do projeto.");
            throw new ArgumentException($"Projeto com ID {projetoId} não foi atualizado.");
        }
    }

    private static bool EhTransicaoPermitida(ProjetoStatus statusAtual, ProjetoStatus novoStatus)
    {
        // Permite manter o mesmo status ou mover uma posição para frente/trás
        return Math.Abs((int)novoStatus - (int)statusAtual) <= 1;
    }

    /// <summary>
    /// Adiciona um usuário a um projeto.
    /// </summary>
    /// <param name="projetoId">ID do projeto.</param>
    /// <param name="usuarioId">ID do usuário a ser adicionado.</param>
    /// <param name="funcao">Função do usuário no projeto.</param>
    /// <returns>O DTO do projeto com o usuário adicionado.</returns>
    /// <exception cref="ArgumentException">Lançada se o projeto ou o usuário não forem encontrados.</exception>
    public async Task<Projeto> AdicionarUsuarioAoProjetoAsync(Guid projetoId, Guid usuarioId, FuncaoNoProjeto funcao)
    {
        var projeto = await _context.Projetos
                                    .Include(p => p.UsuariosDoProjeto)
                                    .FirstOrDefaultAsync(p => p.Id == projetoId && p.Ativo);

        if (projeto == null)
        {
            throw new ArgumentException($"Projeto com ID {projetoId} não encontrado.");
        }

        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId && u.Ativo);
        if (usuario == null)
        {
            throw new ArgumentException($"Usuário com ID {usuarioId} não encontrado.");
        }

        projeto.AdicionarUsuario(usuarioId, funcao);
        projeto.DtAtualizacao = DateTime.UtcNow;

        _context.Projetos.Update(projeto);
        await _context.SaveChangesAsync();

        return projeto;
    }

    /// <summary>
    /// Adiciona à equipe um usuário já cadastrado e ativo, buscando pelo e-mail.
    /// Se ele já estiver na equipe, só atualiza a função.
    /// </summary>
    public async Task AdicionarUsuarioPorEmailAsync(Guid projetoId, string email, FuncaoNoProjeto funcao)
    {
        var emailNormalizado = AutenticacaoService.NormalizarEmail(email);

        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == emailNormalizado);
        if (usuario == null)
        {
            throw new ArgumentException("Não há usuário ativo com este e-mail. Peça ao administrador para cadastrá-lo.");
        }

        var projeto = await _context.Projetos
                                    .Include(p => p.UsuariosDoProjeto)
                                    .FirstOrDefaultAsync(p => p.Id == projetoId);
        if (projeto == null)
        {
            throw new ArgumentException($"Projeto com ID {projetoId} não encontrado.");
        }

        if (projeto.UsuarioId == usuario.Id)
        {
            throw new ArgumentException("Este usuário é o proprietário do projeto.");
        }

        var existente = projeto.UsuariosDoProjeto.FirstOrDefault(pu => pu.UsuarioId == usuario.Id);
        if (existente != null)
        {
            existente.Role = funcao;
        }
        else
        {
            projeto.AdicionarUsuario(usuario.Id, funcao);
        }

        projeto.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Remove um usuário de um projeto.
    /// </summary>
    /// <param name="projetoId">ID do projeto.</param>
    /// <param name="usuarioId">ID do usuário a ser removido.</param>
    /// <returns>O DTO do projeto com o usuário removido.</returns>
    /// <exception cref="ArgumentException">Lançada se o projeto não for encontrado.</exception>
    public async Task<Projeto> RemoverUsuarioDoProjetoAsync(Guid projetoId, Guid usuarioId)
    {
        var projeto = await _context.Projetos
                                    .Include(p => p.UsuariosDoProjeto)
                                    .FirstOrDefaultAsync(p => p.Id == projetoId && p.Ativo);

        if (projeto == null)
        {
            throw new ArgumentException($"Projeto com ID {projetoId} não encontrado.");
        }

        projeto.RemoverUsuario(usuarioId);
        projeto.DtAtualizacao = DateTime.UtcNow;

        _context.Projetos.Update(projeto);
        await _context.SaveChangesAsync();

        return projeto;
    }

    /// <summary>
    /// Adiciona um documento a um projeto existente.
    /// </summary>
    /// <param name="projetoId">ID do projeto ao qual o documento será adicionado.</param>
    /// <param name="dto">Dados do documento a ser adicionado.</param>
    /// <returns>O DTO do documento adicionado.</returns>
    /// <exception cref="ArgumentException">
    /// Lançada se o projeto não for encontrado, não puder ser editado,
    /// ou se o documento com a mesma URL já existir no projeto.
    /// </exception>
    public async Task<ProjetoDocumento> AdicionarDocumentoAsync(Guid projetoId, AdicionarDocumentoRequestDTO dto)
    {
        var projeto = await _context.Projetos
            .Include(p => p.Documentos)
            .FirstOrDefaultAsync(p => p.Id == projetoId && p.Ativo);

        if (projeto == null)
            throw new ArgumentException($"Projeto com ID {projetoId} não encontrado.");

        bool documentoJaExiste = projeto.Documentos != null &&
            projeto.Documentos.Any(d => d.BlobUrl != null && d.BlobUrl == dto.UrlArquivo);

        if (documentoJaExiste)
            throw new ArgumentException("Já existe um documento com essa URL neste projeto.");

        projeto.AdicionarDocumento(dto.NomeArquivo, dto.UrlArquivo, dto.TipoDocumento);
        projeto.DtAtualizacao = DateTime.UtcNow;

        _context.Projetos.Update(projeto);
        await _context.SaveChangesAsync();

        var documentoAdicionado = projeto.Documentos?.LastOrDefault();
        if (documentoAdicionado == null)
            throw new InvalidOperationException("Documento não foi adicionado corretamente.");

        return documentoAdicionado;
    }
}
