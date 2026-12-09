using Cultiva.API.Application.DTOs;
using Cultiva.API.Application.Services;
using Cultiva.API.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cultiva.API.Controllers;

/// <summary>
/// Tela de usuários do superadministrador: quem pode entrar no Cultiva.
/// </summary>
[ApiController]
[Authorize(Policy = "ApenasAdministrador")]
[Route("gestao-usuarios")]
public class GestaoUsuarioController : ControllerBase
{
    private readonly GestaoUsuarioService _service;

    public GestaoUsuarioController(GestaoUsuarioService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<UsuarioGestaoDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar()
        => Ok(await _service.ListarAsync());

    [HttpPost]
    [ProducesResponseType(typeof(UsuarioGestaoDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Cadastrar([FromBody] CadastrarUsuarioDTO dto)
    {
        try
        {
            var usuario = await _service.CadastrarAsync(dto);
            return StatusCode(StatusCodes.Status201Created, usuario);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(UsuarioGestaoDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarUsuarioDTO dto)
    {
        try
        {
            return Ok(await _service.AtualizarAsync(id, dto, User.ObterUsuarioId()));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPatch("{id}/ativo")]
    [ProducesResponseType(typeof(UsuarioGestaoDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AlterarAtivo(Guid id, [FromBody] AlterarAtivoUsuarioDTO dto)
    {
        try
        {
            return Ok(await _service.AlterarAtivoAsync(id, dto.Ativo, User.ObterUsuarioId()));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
