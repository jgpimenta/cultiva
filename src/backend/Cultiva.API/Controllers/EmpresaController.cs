using Cultiva.API.Application.DTOs;
using Cultiva.API.Application.Services;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cultiva.API.Controllers;

/// <summary>
/// Controller responsável pelos endpoints RESTful de gerenciamento de empresas.
/// Toda a lógica de negócio é delegada ao EmpresaService;
/// o controller cuida apenas do mapeamento HTTP e tratamento de erros.
/// </summary>
[ApiController]
// Cadastro de empresas: só o superadministrador. A lista de opções (para escolher
// a empresa de um projeto) fica liberada a qualquer usuário autenticado.
[Authorize]
[Route("[controller]")]
public class EmpresaController : ControllerBase
{
    private readonly EmpresaService _empresaService;
    private readonly ILogger<EmpresaController> _logger;

    public EmpresaController(EmpresaService empresaService, ILogger<EmpresaController> logger)
    {
        _empresaService = empresaService;
        _logger = logger;
    }

    // =========================================================================
    // POST — Criar empresa
    // =========================================================================

    /// <summary>
    /// Cria uma nova empresa no sistema.
    /// </summary>
    /// <param name="dto">Dados da empresa a ser criada.</param>
    /// <returns>A empresa recém-criada.</returns>
    /// <response code="201">Empresa criada com sucesso.</response>
    /// <response code="400">Dados inválidos ou CNPJ duplicado.</response>
    /// <response code="500">Erro interno no servidor.</response>
    [Authorize(Policy = "ApenasAdministrador")]
    [HttpPost("nova-empresa")]
    [ProducesResponseType(typeof(EmpresaResponseDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CriarEmpresa([FromBody] EmpresaRequestDTO dto)
    {
        try
        {
            // Mapeia o DTO de entrada para a entidade de domínio
            var novaEmpresa = new Empresa
            {
                RazaoSocial = dto.RazaoSocial,
                NomeFantasia = dto.NomeFantasia,
                CNPJ = new string(dto.CNPJ.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant(),
                TipoEmpresa = dto.TipoEmpresa,
                TelefoneComercial = dto.TelefoneComercial,
                Whatsapp = dto.Whatsapp,
                InscricaoEstadual = dto.InscricaoEstadual,
                DtConstituicao = dto.DtConstituicao,
                Observacao = dto.Observacao,
                Email = dto.Email,
                Site = dto.Site,
                Instagram = dto.Instagram,
                Facebook = dto.Facebook,
                Linkedin = dto.Linkedin,
                TikTok = dto.TikTok,
                Ativo = true,
                DtCriacao = DateTime.UtcNow
            };

            var empresaCriada = await _empresaService.CriarEmpresaAsync(novaEmpresa);

            // Retorna 201 com o header Location apontando para o endpoint de leitura
            return CreatedAtAction(
                nameof(ObterEmpresaPorId),
                new { id = empresaCriada.Id },
                MapToEmpresaResponseDTO(empresaCriada));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro de validação ao criar empresa: {Message}", ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao criar empresa.");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    // =========================================================================
    // PUT — Atualizar empresa
    // =========================================================================

    /// <summary>
    /// Atualiza os dados de uma empresa existente.
    /// </summary>
    /// <param name="id">ID da empresa a ser atualizada.</param>
    /// <param name="dto">Dados atualizados da empresa.</param>
    /// <returns>A empresa com os dados atualizados.</returns>
    /// <response code="200">Empresa atualizada com sucesso.</response>
    /// <response code="400">Dados inválidos.</response>
    /// <response code="404">Empresa não encontrada.</response>
    /// <response code="500">Erro interno no servidor.</response>
    [Authorize(Policy = "ApenasAdministrador")]
    [HttpPut("atualizar-empresa/{id}")]
    [ProducesResponseType(typeof(EmpresaResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AtualizarEmpresa(Guid id, [FromBody] EmpresaRequestAtualizarDTO dto)
    {
        try
        {
            // Mapeia o DTO para a entidade — o service decide quais campos aplicar
            var empresaParaAtualizar = new Empresa
            {
                RazaoSocial = dto.RazaoSocial,
                NomeFantasia = dto.NomeFantasia,
                TipoEmpresa = dto.TipoEmpresa,
                TelefoneComercial = dto.TelefoneComercial,
                Whatsapp = dto.Whatsapp,
                InscricaoEstadual = dto.InscricaoEstadual,
                DtConstituicao = dto.DtConstituicao,
                Observacao = dto.Observacao,
                Email = dto.Email,
                Site = dto.Site,
                Instagram = dto.Instagram,
                Facebook = dto.Facebook,
                Linkedin = dto.Linkedin,
                TikTok = dto.TikTok
            };

            var empresaAtualizada = await _empresaService.AtualizarEmpresaAsync(id, empresaParaAtualizar);
            return Ok(MapToEmpresaResponseDTO(empresaAtualizada));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro ao atualizar empresa {Id}: {Message}", id, ex.Message);

            // Distingue entre "não encontrada" (404) e validações de negócio (400)
            if (ex.Message.Contains("não encontrada"))
                return NotFound(new { message = ex.Message });

            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao atualizar empresa {Id}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    // =========================================================================
    // GET — Obter empresa por ID
    // =========================================================================

    /// <summary>
    /// Obtém uma empresa pelo seu ID.
    /// </summary>
    /// <param name="id">ID da empresa.</param>
    /// <returns>Os dados da empresa encontrada.</returns>
    /// <response code="200">Empresa encontrada.</response>
    /// <response code="404">Empresa não encontrada.</response>
    /// <response code="500">Erro interno no servidor.</response>
    [Authorize(Policy = "ApenasAdministrador")]
    [HttpGet("obter-empresa-por-id/{id}")]
    [ProducesResponseType(typeof(EmpresaResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObterEmpresaPorId(Guid id)
    {
        try
        {
            var empresa = await _empresaService.ObterEmpresaPorIdAsync(id);

            if (empresa == null)
                return NotFound(new { message = $"Empresa com ID {id} não encontrada." });

            return Ok(MapToEmpresaResponseDTO(empresa));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao obter empresa {Id}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    // =========================================================================
    // GET — Pesquisar empresas
    // =========================================================================

    /// <summary>
    /// Pesquisa empresas com base em critérios opcionais via query string.
    /// Todos os parâmetros são opcionais e podem ser combinados.
    /// </summary>
    /// <param name="razaoSocial">Filtro parcial pela razão social.</param>
    /// <param name="nomeFantasia">Filtro parcial pelo nome fantasia.</param>
    /// <param name="cnpj">Filtro exato pelo CNPJ.</param>
    /// <param name="tipoEmpresa">Filtro pelo tipo da empresa.</param>
    /// <param name="apenasAtivas">Se true (padrão), retorna apenas empresas ativas.</param>
    /// <returns>Lista de empresas que correspondem aos critérios.</returns>
    [Authorize(Policy = "ApenasAdministrador")]
    [HttpGet("pesquisar")]
    [ProducesResponseType(typeof(IEnumerable<EmpresaResumoDTO>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<EmpresaResumoDTO>>> PesquisarEmpresas(
        [FromQuery] string? razaoSocial,
        [FromQuery] string? nomeFantasia,
        [FromQuery] string? cnpj,
        [FromQuery] TipoEmpresa? tipoEmpresa,
        [FromQuery] bool apenasAtivas = true)
    {
        try
        {
            var empresas = await _empresaService.PesquisarEmpresasAsync(
                razaoSocial, nomeFantasia, cnpj, tipoEmpresa, apenasAtivas);

            // Retorna o DTO resumido para economizar banda em listagens
            var resultado = empresas.Select(MapToEmpresaResumoDTO).ToList();
            return Ok(resultado);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao pesquisar empresas.");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    // =========================================================================
    // GET — Opções de empresas (qualquer usuário autenticado)
    // =========================================================================

    /// <summary>
    /// Lista resumida das empresas ativas, usada para escolher a empresa de um projeto.
    /// </summary>
    [HttpGet("opcoes")]
    [ProducesResponseType(typeof(IEnumerable<EmpresaResumoDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<EmpresaResumoDTO>>> ListarOpcoes()
    {
        var empresas = await _empresaService.PesquisarEmpresasAsync(apenasAtivas: true);
        return Ok(empresas.Select(MapToEmpresaResumoDTO).ToList());
    }

    // =========================================================================
    // PATCH — Atualizar CNPJ
    // =========================================================================

    /// <summary>
    /// Atualiza o CNPJ de uma empresa (campo crítico, alterado separadamente).
    /// </summary>
    /// <param name="id">ID da empresa a ser atualizada.</param>
    /// <param name="cnpj">CNPJ da empresa.</param>
    /// <response code="204">CNPJ atualizado com sucesso.</response>
    /// <response code="400">CNPJ inválido ou já usado por outra empresa.</response>
    /// <response code="404">Empresa não encontrada.</response>
    /// <response code="500">Erro interno no servidor.</response>
    [Authorize(Policy = "ApenasAdministrador")]
    [HttpPatch("atualizar-cnpj/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AtualizarCNPJ(Guid id, [FromQuery] string cnpj)
    {
        try
        {
            await _empresaService.AtualizarCNPJAsync(id, cnpj);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro ao atualizar o CNPJ da empresa {Id}: {Message}", id, ex.Message);

            if (ex.Message.Contains("não encontrada"))
                return NotFound(new { message = ex.Message });

            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao atualizar CNPJ {Id}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    // =========================================================================
    // PATCH — Ativar empresa
    // =========================================================================

    /// <summary>
    /// Reativa uma empresa previamente desativada.
    /// </summary>
    /// <param name="id">ID da empresa a ser ativada.</param>
    /// <response code="204">Empresa ativada com sucesso.</response>
    /// <response code="404">Empresa não encontrada.</response>
    /// <response code="500">Erro interno no servidor.</response>
    [Authorize(Policy = "ApenasAdministrador")]
    [HttpPatch("ativar-empresa/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AtivarEmpresa(Guid id)
    {
        try
        {
            await _empresaService.AtivarDesativarEmpresaAsync(id, true);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro ao ativar empresa {Id}: {Message}", id, ex.Message);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao ativar empresa {Id}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    // =========================================================================
    // DELETE — Desativar empresa (soft delete)
    // =========================================================================

    /// <summary>
    /// Desativa uma empresa (soft delete). O registro permanece no banco de dados.
    /// Não é possível desativar uma empresa com projetos ativos.
    /// </summary>
    /// <param name="id">ID da empresa a ser desativada.</param>
    /// <response code="204">Empresa desativada com sucesso.</response>
    /// <response code="400">Empresa possui projetos ativos.</response>
    /// <response code="404">Empresa não encontrada.</response>
    /// <response code="500">Erro interno no servidor.</response>
    [Authorize(Policy = "ApenasAdministrador")]
    [HttpDelete("desativar-empresa/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DesativarEmpresa(Guid id)
    {
        try
        {
            await _empresaService.AtivarDesativarEmpresaAsync(id, false);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro ao desativar empresa {Id}: {Message}", id, ex.Message);

            if (ex.Message.Contains("não encontrada"))
                return NotFound(new { message = ex.Message });

            // Retorna 400 se a regra de negócio (projetos ativos) impedir a desativação
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao desativar empresa {Id}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    // =========================================================================
    // DELETE — Remover empresa permanentemente (hard delete)
    // =========================================================================

    /// <summary>
    /// Remove permanentemente uma empresa do banco de dados.
    /// Use somente quando necessário; prefira o soft delete (desativar).
    /// </summary>
    /// <param name="id">ID da empresa a ser removida.</param>
    /// <response code="204">Empresa removida com sucesso.</response>
    /// <response code="400">Empresa possui projetos ativos e não pode ser removida.</response>
    /// <response code="404">Empresa não encontrada.</response>
    /// <response code="500">Erro interno no servidor.</response>
    [Authorize(Policy = "ApenasAdministrador")]
    [HttpDelete("deletar-empresa/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeletarEmpresa(Guid id)
    {
        try
        {
            await _empresaService.DeletarEmpresaAsync(id);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro ao deletar empresa {Id}: {Message}", id, ex.Message);

            if (ex.Message.Contains("não encontrada"))
                return NotFound(new { message = ex.Message });

            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao deletar empresa {Id}.", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    // =========================================================================
    // Métodos privados de mapeamento
    // =========================================================================

    /// <summary>
    /// Mapeia uma entidade Empresa para o DTO completo de resposta.
    /// Centraliza o mapeamento para evitar duplicação de código nos action methods.
    /// </summary>
    private static EmpresaResponseDTO MapToEmpresaResponseDTO(Empresa empresa)
    {
        return new EmpresaResponseDTO
        {
            Id = empresa.Id,
            RazaoSocial = empresa.RazaoSocial,
            NomeFantasia = empresa.NomeFantasia,
            CNPJ = empresa.CNPJ,
            TipoEmpresa = empresa.TipoEmpresa,
            TelefoneComercial = empresa.TelefoneComercial,
            Whatsapp = empresa.Whatsapp,
            InscricaoEstadual = empresa.InscricaoEstadual,
            DtConstituicao = empresa.DtConstituicao,
            Observacao = empresa.Observacao,
            Email = empresa.Email,
            Site = empresa.Site,
            Instagram = empresa.Instagram,
            Facebook = empresa.Facebook,
            Linkedin = empresa.Linkedin,
            TikTok = empresa.TikTok,
            Ativo = empresa.Ativo,
            DtCriacao = empresa.DtCriacao,
            DtAtualizacao = empresa.DtAtualizacao,
            // Count() é seguro aqui pois as coleções já foram carregadas via Include()
            TotalUsuarios = empresa.Usuarios?.Count ?? 0,
            TotalProjetos = empresa.Projetos?.Count ?? 0
        };
    }

    /// <summary>
    /// Mapeia uma entidade Empresa para o DTO resumido, utilizado em listagens.
    /// </summary>
    private static EmpresaResumoDTO MapToEmpresaResumoDTO(Empresa empresa)
    {
        return new EmpresaResumoDTO
        {
            Id = empresa.Id,
            RazaoSocial = empresa.RazaoSocial,
            NomeFantasia = empresa.NomeFantasia,
            CNPJ = empresa.CNPJ,
            TipoEmpresa = empresa.TipoEmpresa,
            Ativo = empresa.Ativo
        };
    }
}