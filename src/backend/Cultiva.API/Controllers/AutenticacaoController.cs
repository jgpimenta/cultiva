using Cultiva.API.Application.DTOs;
using Cultiva.API.Application.Services;
using Cultiva.API.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cultiva.API.Controllers;

[ApiController]
[Route("[controller]")]
public class AutenticacaoController : ControllerBase
{
    private readonly AutenticacaoService _autenticacaoService;
    private readonly ILogger<AutenticacaoController> _logger;

    public AutenticacaoController(AutenticacaoService autenticacaoService, ILogger<AutenticacaoController> logger)
    {
        _autenticacaoService = autenticacaoService;
        _logger = logger;
    }

    /// <summary>
    /// Cadastra um usuário com e-mail e senha. Só o administrador pode cadastrar usuários.
    /// </summary>
    [HttpPost("cadastro/usuario")]
    [Authorize(Policy = "ApenasAdministrador")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> NovoUsuario([FromBody] AutenticacaoRequestDTO request)
    {
        try
        {
            var id = await _autenticacaoService.NovoUsuarioAsync(request.Nome, request.CPF, request.Email, request.WhatsApp, request.Password);
            return StatusCode(StatusCodes.Status201Created, new { id });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
    }

    [HttpPost("login/usuario")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LoginUsuario([FromBody] AutenticacaoRequestDTO request)
    {
        try
        {
            var token = await _autenticacaoService.LoginUsuarioAsync(request.CPF, request.Email, request.Password);
            return Ok(token);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    /// <summary>
    /// Realiza login com um token ID do Google e retorna um JWT do Cultiva.
    /// Só entra quem já está cadastrado e ativo na base de usuários.
    /// </summary>
    [HttpPost("cadastro/google")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UsuarioGoogle([FromBody] GoogleLoginRequestDTO request)
    {
        if (string.IsNullOrWhiteSpace(request.GoogleIdToken))
            return BadRequest(new { mensagem = "O token do Google é obrigatório." });

        try
        {
            var token = await _autenticacaoService.LoginGoogleAsync(request.GoogleIdToken);
            return Ok(token);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado no login com Google.");
            return StatusCode(500, new { mensagem = "Erro inesperado ao entrar. Tente novamente." });
        }
    }

    /// <summary>
    /// Logoff completo: invalida no servidor todos os tokens do usuário logado.
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await _autenticacaoService.LogoutAsync(User.ObterUsuarioId());
        return NoContent();
    }

    /// <summary>
    /// Retorna os dados do usuário autenticado extraídos do JWT.
    /// </summary>
    [HttpGet("ver-perfil")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult ObterPerfil()
    {
        return Ok(new
        {
            usuarioId = User.ObterUsuarioId(),
            email = User.ObterEmail(),
            nome = User.ObterNome(),
            role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value,
            whatsapp = User.ObterWhatsApp(),
            administrador = User.EhAdministrador(),
            tokenValido = true
        });
    }
}
