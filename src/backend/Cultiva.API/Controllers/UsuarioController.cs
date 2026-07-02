using Cultiva.API.Application.DTOs.Auth;
using Cultiva.API.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cultiva.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsuarioController : ControllerBase
{
    private readonly UsuarioService _usuarioService;
    private readonly ILogger<UsuarioController> _logger;

    public UsuarioController(UsuarioService usuarioService, ILogger<UsuarioController> logger)
    {
        _usuarioService = usuarioService;
        _logger = logger;
    }

    [HttpPost("confirmar-email")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AutenticacaoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ConfirmarEmail(Guid Id)
    {
        var sucesso = await _usuarioService.ConfirmarEmailUsuarioAsync(Id);

        if (!sucesso)
        {
            //return NotFound($"Usuário com ID {id} não encontrado.");
            return NotFound(new { mensagem = $"Usuário com ID {Id} não encontrado." });
        }

        return Ok(new { mensagem = $"E-mail do usuário {Id} confirmado com sucesso." });
    }

    [HttpPut("definir-senha")]
    public async Task<IActionResult> DefinirSenha(Guid Id, [FromBody] string novaSenha)
    {
        var sucesso = await _usuarioService.DefinirSenhaUsuarioAsync(Id, novaSenha);

        if (!sucesso)
        {
            return NotFound(new { mensagem = $"Usuário com ID {Id} não encontrado." });
        }

        return Ok(new { mensagem = $"Senha do usuário {Id} definida com sucesso." });
    }
}

