using Cultiva.API.Application.DTOs;
using Cultiva.API.Application.Services;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Cultiva.API.Controllers;

[ApiController]
[Authorize]
[Route("[controller]")]
public class ProjetoController : ControllerBase
{
    private readonly ProjetoService _projetoService;
    private readonly AcessoProjetoService _acesso;
    private readonly ILogger<ProjetoController> _logger;

    public ProjetoController(ProjetoService projetoService, AcessoProjetoService acesso, ILogger<ProjetoController> logger)
    {
        _projetoService = projetoService;
        _acesso = acesso;
        _logger = logger;
    }

    private const string MensagemSemPermissao = "Você não tem permissão para esta ação neste projeto.";

    /// <summary>Função do usuário logado no projeto (null = sem acesso ou projeto inexistente).</summary>
    private Task<FuncaoNoProjeto?> MinhaFuncaoAsync(Guid projetoId)
        => _acesso.ObterFuncaoAsync(projetoId, User.ObterUsuarioId(), User.EhAdministrador());

    /// <summary>
    /// 404 quando o usuário nem enxerga o projeto (não revela que ele existe);
    /// 403 quando enxerga, mas a função não permite a ação.
    /// </summary>
    private IActionResult SemAcesso(Guid projetoId, FuncaoNoProjeto? funcao)
        => funcao is null
            ? NotFound(new { message = $"Projeto com ID {projetoId} não encontrado." })
            : StatusCode(StatusCodes.Status403Forbidden, new { message = MensagemSemPermissao });

    /// <summary>
    /// Cria um novo projeto.
    /// </summary>
    /// <param name="projetoDto">Dados do projeto a ser criado.</param>
    /// <returns>O projeto recém-criado.</returns>
    /// <response code="201">Retorna o projeto recém-criado.</response>
    /// <response code="400">Se os dados do projeto forem inválidos.</response>
    /// <response code="500">Se ocorrer um erro interno no servidor.</response>
    [HttpPost("novo-projeto")]
    [ProducesResponseType(typeof(ProjetoResponseDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CriarProjeto([FromBody] ProjetoRequestDTO projetoDto)
    {
        try
        {
            var novoprojeto = new Projeto
            {
                Titulo = projetoDto.Titulo,
                Descricao = projetoDto.Descricao,
                NumeroSalic = projetoDto.NumeroSalic,
                Resumo = projetoDto.Resumo,
                Modalidades = projetoDto.Modalidades,
                Objetivo = projetoDto.Objetivo,
                Justificativa = projetoDto.Justificativa,
                Metodologia = projetoDto.Metodologia,
                Segmento = projetoDto.Segmento,
                Status = projetoDto.Status ?? ProjetoStatus.Incluido, // Define um valor padrão se não for fornecido
                Prioridade = projetoDto.Prioridade ?? TarefaPrioridade.Media, // Define um valor padrão
                DtPrevistaInicio = projetoDto.DtPrevistaInicio,
                DtPrevistaFim = projetoDto.DtPrevistaFim,
                PublicoEstimado = projetoDto.PublicoEstimado,
                EmpresaId = projetoDto.EmpresaId,
                // Quem cria o projeto é o proprietário dele
                UsuarioId = User.ObterUsuarioId(),
                Ativo = true,
                DtCriacao = DateTime.UtcNow
            };

            var projetoCriado = await _projetoService.CriarProjetoAsync(novoprojeto);
            return CreatedAtAction(nameof(ObterProjetoPorId), new { id = projetoCriado.Id }, MapToProjetoDTO(projetoCriado, FuncaoNoProjeto.Proprietario));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro de validação ao criar projeto: {Message}", ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao criar projeto.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Ocorreu um erro interno ao criar o projeto." });
        }
    }

    /// <summary>
    /// Atualiza um projeto existente.
    /// </summary>
    /// <param name="id">ID do projeto a ser atualizado.</param>
    /// <param name="projetoDto">Dados atualizados do projeto.</param>
    /// <returns>O projeto atualizado.</returns>
    /// <response code="200">Retorna o projeto atualizado.</response>
    /// <response code="400">Se os dados do projeto forem inválidos ou o projeto não puder ser editado.</response>
    /// <response code="404">Se o projeto não for encontrado.</response>
    /// <response code="500">Se ocorrer um erro interno no servidor.</response>
    [HttpPut("atualizar-projeto/{id}")]
    [ProducesResponseType(typeof(ProjetoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AtualizarProjeto(Guid id, [FromBody] ProjetoRequestDTO projetoDto)
    {
        // Obter o ID do usuário logado (exemplo, ajuste conforme sua autenticação)
        var usuarioLogado = ObterUserId();
        if (usuarioLogado == Guid.Empty)
        {
            return Unauthorized(new { message = "Usuário não autenticado." });
        }

        var funcao = await MinhaFuncaoAsync(id);
        if (!AcessoProjetoService.PodeEditarProjeto(funcao))
        {
            return SemAcesso(id, funcao);
        }

        try
        {
            var projeto = new Projeto
            {
                Titulo = projetoDto.Titulo,
                Descricao = projetoDto.Descricao,
                NumeroSalic = projetoDto.NumeroSalic,
                Resumo = projetoDto.Resumo,
                Modalidades = projetoDto.Modalidades,
                Objetivo = projetoDto.Objetivo,
                Justificativa = projetoDto.Justificativa,
                Metodologia = projetoDto.Metodologia,
                Segmento = projetoDto.Segmento,
                Status = projetoDto.Status ?? ProjetoStatus.Incluido, // Define um valor padrão se não for fornecido
                Prioridade = projetoDto.Prioridade ?? TarefaPrioridade.Media, // Define um valor padrão
                DtPrevistaInicio = projetoDto.DtPrevistaInicio,
                DtPrevistaFim = projetoDto.DtPrevistaFim,
                PublicoEstimado = projetoDto.PublicoEstimado,
                EmpresaId = projetoDto.EmpresaId,
                UsuarioId = projetoDto.UsuarioId,
                DtCriacao = DateTime.UtcNow
            };

            var projetoAtualizado = await _projetoService.AtualizarProjetoAsync(id, projeto, usuarioLogado);
            return Ok(MapToProjetoDTO(projetoAtualizado, funcao));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro de validação ou projeto não encontrado/editável ao atualizar projeto {Id}: {Message}", id, ex.Message);
            if (ex.Message.Contains("não encontrado"))
            {
                return NotFound(new { message = ex.Message });
            }
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao atualizar projeto com ID {Id}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Ocorreu um erro interno ao atualizar o projeto." });
        }
    }

    /// <summary>
    /// Adiciona um documento a um projeto.
    /// </summary>
    /// <param name="id">ID do projeto.</param>
    /// <param name="dto">Dados do documento a ser adicionado.</param>
    /// <returns>O documento adicionado.</returns>
    /// <response code="201">Documento adicionado com sucesso.</response>
    /// <response code="400">Dados inválidos ou projeto não editável.</response>
    /// <response code="404">Projeto não encontrado.</response>
    /// <response code="500">Erro interno no servidor.</response>
    [HttpPost("documentos/{id}")]
    [ProducesResponseType(typeof(ProjetoDocumentoResponseDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AdicionarDocumento(Guid id, [FromBody] AdicionarDocumentoRequestDTO dto)
    {
        var funcao = await MinhaFuncaoAsync(id);
        if (!AcessoProjetoService.PodeEditarProjeto(funcao))
        {
            return SemAcesso(id, funcao);
        }

        try
        {
            var documento = await _projetoService.AdicionarDocumentoAsync(id, dto);

            // Retorna 201 Created apontando para o projeto pai
            return CreatedAtAction(nameof(ObterProjetoPorId), new { id = documento.ProjetoId }, documento);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro ao adicionar documento ao projeto {ProjetoId}: {Message}", id, ex.Message);

            // Distingue entre "não encontrado" e outras validações de negócio
            if (ex.Message.Contains("não encontrado"))
                return NotFound(new { message = ex.Message });

            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao adicionar documento ao projeto {ProjetoId}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Ocorreu um erro interno ao adicionar o documento." });
        }
    }

    /// <summary>
    /// Adiciona um usuário a um projeto.
    /// </summary>
    /// <param name="id">ID do projeto.</param>
    /// <param name="dto">Dados do usuário a ser adicionado e sua função.</param>
    /// <returns>O projeto com o usuário adicionado.</returns>
    /// <response code="200">Retorna o projeto com o usuário adicionado.</response>
    /// <response code="400">Se os dados forem inválidos.</response>
    /// <response code="404">Se o projeto ou usuário não forem encontrados.</response>
    /// <response code="500">Se ocorrer um erro interno no servidor.</response>
    [HttpPost("adicionar-usuarios-projeto/{id}")]
    [ProducesResponseType(typeof(ProjetoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AdicionarUsuarioAoProjeto(Guid id, [FromBody] AdicionarUsuarioProjetoDTO dto)
    {
        var funcao = await MinhaFuncaoAsync(id);
        if (!AcessoProjetoService.PodeGerenciarEquipe(funcao))
        {
            return SemAcesso(id, funcao);
        }

        if (dto.Funcao == FuncaoNoProjeto.Proprietario)
        {
            return BadRequest(new { message = "O proprietário é sempre quem criou o projeto. Escolha Gestor, Colaborador ou Visualizador." });
        }

        try
        {
            await _projetoService.AdicionarUsuarioAoProjetoAsync(id, dto.UsuarioId, dto.Funcao);
            var projeto = await _projetoService.ObterProjetoPorIdAsync(id);
            return Ok(MapToProjetoDTO(projeto!, funcao));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro ao adicionar usuário {UsuarioId} ao projeto {ProjetoId}: {Message}", dto.UsuarioId, id, ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao adicionar usuário ao projeto com ID {Id}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Ocorreu um erro interno ao adicionar o usuário ao projeto." });
        }
    }

    /// <summary>
    /// Adiciona à equipe do projeto um usuário já cadastrado, pelo e-mail.
    /// Só o proprietário, o gestor do projeto ou o administrador podem.
    /// </summary>
    [HttpPost("equipe/{id}")]
    [ProducesResponseType(typeof(ProjetoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AdicionarUsuarioPorEmail(Guid id, [FromBody] AdicionarUsuarioPorEmailDTO dto)
    {
        var funcao = await MinhaFuncaoAsync(id);
        if (!AcessoProjetoService.PodeGerenciarEquipe(funcao))
        {
            return SemAcesso(id, funcao);
        }

        if (dto.Funcao == FuncaoNoProjeto.Proprietario)
        {
            return BadRequest(new { message = "O proprietário é sempre quem criou o projeto. Escolha Gestor, Colaborador ou Visualizador." });
        }

        try
        {
            await _projetoService.AdicionarUsuarioPorEmailAsync(id, dto.Email, dto.Funcao);
            var projeto = await _projetoService.ObterProjetoPorIdAsync(id);
            return Ok(MapToProjetoDTO(projeto!, funcao));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Remove um usuário de um projeto.
    /// </summary>
    /// <param name="id">ID do projeto.</param>
    /// <param name="usuarioId">ID do usuário a ser removido.</param>
    /// <returns>O projeto com o usuário removido.</returns>
    /// <response code="200">Retorna o projeto com o usuário removido.</response>
    /// <response code="400">Se os dados forem inválidos.</response>
    /// <response code="404">Se o projeto não for encontrado.</response>
    /// <response code="500">Se ocorrer um erro interno no servidor.</response>
    [HttpDelete("usuarios/{projetoId}/{usuarioId}")]
    [ProducesResponseType(typeof(ProjetoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RemoverUsuarioDoProjeto(Guid projetoId, Guid usuarioId)
    {
        var funcao = await MinhaFuncaoAsync(projetoId);
        if (!AcessoProjetoService.PodeGerenciarEquipe(funcao))
        {
            return SemAcesso(projetoId, funcao);
        }

        try
        {
            await _projetoService.RemoverUsuarioDoProjetoAsync(projetoId, usuarioId);
            var projeto = await _projetoService.ObterProjetoPorIdAsync(projetoId);
            return Ok(MapToProjetoDTO(projeto!, funcao));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro ao remover usuário {UsuarioId} do projeto {ProjetoId}: {Message}", usuarioId, projetoId, ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao remover usuário do projeto com ID {Id}.", projetoId);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Ocorreu um erro interno ao remover o usuário do projeto." });
        }
    }

    /// <summary>
    /// Obtém um projeto pelo seu ID.
    /// </summary>
    /// <param name="id">ID do projeto.</param>
    /// <returns>O projeto correspondente.</returns>
    /// <response code="200">Retorna o projeto.</response>
    /// <response code="404">Se o projeto não for encontrado.</response>
    /// <response code="500">Se ocorrer um erro interno no servidor.</response>
    [HttpGet("obter-projeto-por-id/{id}")]
    [ProducesResponseType(typeof(ProjetoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObterProjetoPorId(Guid id)
    {
        try
        {
            var funcao = await MinhaFuncaoAsync(id);
            var projeto = AcessoProjetoService.PodeVer(funcao)
                ? await _projetoService.ObterProjetoPorIdAsync(id)
                : null;

            if (projeto == null)
            {
                return NotFound(new { message = $"Projeto com ID {id} não encontrado." });
            }
            return Ok(MapToProjetoDTO(projeto, funcao));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao obter projeto com ID {Id}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Ocorreu um erro interno ao buscar o projeto." });
        }
    }

    /// <summary>
    /// Pesquisa usuários com base em critérios.
    /// </summary>
    /// <param name="nome">Nome para pesquisa parcial.</param>
    /// <param name="email">Email para pesquisa parcial.</param>
    /// <param name="cpf">CPF para pesquisa exata.</param>
    /// <param name="departamento">Departamento para pesquisa parcial.</param>
    /// <param name="tipoUsuario">Tipo de usuário para pesquisa.</param>
    /// <returns>Lista de usuários que correspondem aos critérios.</returns>
    [HttpGet("pesquisar")]
    public async Task<ActionResult<IEnumerable<ProjetoResponseDTO>>> PesquisarProjetos(
        [FromQuery] string? resumo,
        [FromQuery] TipoSegmento? segmento,
        [FromQuery] string? titulo,
        [FromQuery] ProjetoStatus? status,
        [FromQuery] Guid? usuario,
        [FromQuery] Guid? empresa)
    {
        var usuarioId = User.ObterUsuarioId();
        var administrador = User.EhAdministrador();

        // Só os projetos que o usuário criou ou em que foi adicionado (o administrador vê todos)
        var visiveis = _acesso.ProjetosVisiveis(usuarioId, administrador);
        var projetos = (await _projetoService.PesquisarProjetosAsync(resumo, segmento, titulo, status, usuario, empresa, visiveis)).ToList();

        var funcoes = await _acesso.ObterFuncoesAsync(projetos.Select(p => p.Id), usuarioId, administrador);
        var listaProjetosResponse = projetos
            .Select(projeto => MapToProjetoDTO(projeto, funcoes.TryGetValue(projeto.Id, out var f) ? f : null))
            .ToList();

        return Ok(listaProjetosResponse);
    }

    /// <summary>
    /// Exclui (marca como inativo) um projeto pelo seu ID.
    /// </summary>
    /// <param name="id">ID do projeto a ser excluído.</param>
    /// <returns>Nenhum conteúdo.</returns>
    /// <response code="204">Se o projeto foi excluído com sucesso.</response>
    /// <response code="404">Se o projeto não for encontrado.</response>
    /// <response code="500">Se ocorrer um erro interno no servidor.</response>
    [HttpDelete("deletar-projeto/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeletarProjeto(Guid id)
    {
        var funcao = await MinhaFuncaoAsync(id);
        if (!AcessoProjetoService.PodeExcluirProjeto(funcao))
        {
            return SemAcesso(id, funcao);
        }

        try
        {
            var result = await _projetoService.AtivarDesativarProjetoAsync(id, false);
            if (!result)
            {
                return NotFound(new { message = $"Projeto com ID {id} não encontrado." });
            }
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro ao excluir projeto {Id}: {Message}", id, ex.Message);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao excluir projeto com ID {Id}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Ocorreu um erro interno ao excluir o projeto." });
        }
    }

    /// <summary>
    /// Exclui (marca como inativo) um projeto pelo seu ID.
    /// </summary>
    /// <param name="id">ID do projeto a ser excluído.</param>
    /// <returns>Nenhum conteúdo.</returns>
    /// <response code="204">Se o projeto foi excluído com sucesso.</response>
    /// <response code="404">Se o projeto não for encontrado.</response>
    /// <response code="500">Se ocorrer um erro interno no servidor.</response>
    [HttpPatch("ativar-projeto/{id}")]
    [Authorize(Policy = "ApenasAdministrador")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AtivarProjeto(Guid id)
    {
        try
        {
            var result = await _projetoService.AtivarDesativarProjetoAsync(id, true);
            if (!result)
            {
                return NotFound(new { message = $"Projeto com ID {id} não encontrado." });
            }
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro ao ativar projeto {Id}: {Message}", id, ex.Message);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao ativar projeto com ID {Id}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Ocorreu um erro interno ao ativar o projeto." });
        }
    }

    /// <summary>
    /// Altera o status de um projeto.
    /// </summary>
    /// <param name="id">ID do projeto.</param>
    /// <param name="dto">Dados para alteração de status.</param>
    /// <returns>O projeto com o status atualizado.</returns>
    /// <response code="200">Retorna o projeto com o status atualizado.</response>
    /// <response code="400">Se os dados forem inválidos.</response>
    /// <response code="404">Se o projeto não for encontrado.</response>
    /// <response code="500">Se ocorrer um erro interno no servidor.</response>
    [HttpPatch("status/{id}")]
    [ProducesResponseType(typeof(ProjetoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AlterarStatusProjeto(Guid id, [FromBody] AlterarStatusProjetoDTO dto)
    {
        var usuarioAtualId = ObterUserId();
        if (usuarioAtualId == Guid.Empty)
        {
            return Unauthorized(new { message = "Usuário não autenticado." });
        }

        var funcao = await MinhaFuncaoAsync(id);
        if (!AcessoProjetoService.PodeEditarProjeto(funcao))
        {
            return SemAcesso(id, funcao);
        }

        try
        {
            var projetoAtualizado = await _projetoService.AlterarStatusProjetoAsync(id, dto.NovoStatus, usuarioAtualId, dto.Observacao);
            return Ok(projetoAtualizado);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro ao alterar status do projeto {Id}: {Message}", id, ex.Message);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao alterar status do projeto com ID {Id}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Ocorreu um erro interno ao alterar o status do projeto." });
        }
    }

    private Guid ObterUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                       ?? User.FindFirst("sub")?.Value;

        if (Guid.TryParse(userIdClaim, out var userId))
            return userId;

        return Guid.Empty;
    }

    private ProjetoResponseDTO MapToProjetoDTO(Projeto projeto, FuncaoNoProjeto? minhaFuncao = null)
    {
        return new ProjetoResponseDTO
        {
            Id = projeto.Id,
            Titulo = projeto.Titulo,
            Descricao = projeto.Descricao,
            NumeroSalic = projeto.NumeroSalic,
            Resumo = projeto.Resumo,
            Modalidades = projeto.Modalidades,
            Objetivo = projeto.Objetivo,
            Justificativa = projeto.Justificativa,
            Metodologia = projeto.Metodologia,
            Segmento = projeto.Segmento.Value,
            Status = projeto.Status.Value,
            Prioridade = projeto.Prioridade.Value,
            DtPrevistaInicio = projeto.DtPrevistaInicio,
            DtPrevistaFim = projeto.DtPrevistaFim,
            DtAprovacao = projeto.DtAprovacao,
            PublicoEstimado = projeto.PublicoEstimado,
            ResumoIA = projeto.ResumoIA,
            EmpresaId = projeto.EmpresaId,
            EmpresaNome = projeto.Empresa?.RazaoSocial, // Assume que Empresa tem uma propriedade Nome
            UsuarioId = projeto.UsuarioId,
            ProprietarioNome = projeto.Proprietario?.Nome, // Assume que Usuario tem uma propriedade Nome
            DtCriacao = projeto.DtCriacao,
            DtAtualizacao = projeto.DtAtualizacao,
            MinhaFuncao = minhaFuncao,
            UsuariosDoProjeto = projeto.UsuariosDoProjeto?.Select(pu => new ProjetoUsuarioDTO
            {
                UsuarioId = pu.UsuarioId,
                UsuarioNome = pu.Usuario?.Nome,
                UsuarioEmail = pu.Usuario?.Email,
                Role = pu.Role
            }).ToList(),
            HistoricoDoStatus = projeto.HistoricoDoStatus?.Select(hs => new ProjetoHistoricoStatusDTO
            {
                DoStatus = hs.DoStatus.Value,
                ParaStatus = hs.ParaStatus.Value,
                DtAlteracao = hs.DtAlteracao,
                UsuarioId = hs.UsuarioId,
                Observacoes = hs.Observacoes
            }).ToList()
        };
    }
}
