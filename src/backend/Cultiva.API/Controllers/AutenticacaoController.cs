using Cultiva.API.Application.DTOs.Auth;
using Cultiva.API.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Cultiva.API.Application.DTOs.Auth.AutenticacaoDTO;

namespace Cultiva.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AutenticacaoController : ControllerBase
{
    private readonly AutenticacaoService _autenticacaoService;
    private readonly ILogger<AutenticacaoController> _logger;

    public AutenticacaoController(AutenticacaoService autenticacaoService, ILogger<AutenticacaoController> logger)
    {
        _autenticacaoService = autenticacaoService;
        _logger = logger;
    }

    [HttpPost("cadastro/usuario")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AutenticacaoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> NovoUsuario([FromBody] AutenticaoUsuarioRequestDTO request)
    {
        _logger.LogInformation("Criação de novo usuário (não-google): {Email}", request.Email);

        var authResponse = await _autenticacaoService.NovoUsuarioAsync(request);

        if (authResponse == null)
        {
            // Isso pode ser um e-mail já existente ou outra falha de registro
            return BadRequest("Não foi possível registrar o usuário. O e-mail pode já estar em uso.");
        }

        return Ok(authResponse);
    }

    //////////////////////////////////////////////////////////////////////////////////////////////////////////

    [HttpGet("apenas-admin")]
    //[Authorize(Roles = "Administrador")]
    public IActionResult ApenasAdmin()
    {
        return Ok(new { mensagem = "Você é administrador!" });
    }

    /// <summary>
    /// Realiza login com um token ID do Google e retorna um JWT do Cultiva.
    /// Para obter um token de teste, use o Google OAuth2 Playground em
    /// developers.google.com/oauthplayground com seu Client ID configurado.
    /// </summary>
    [HttpPost("login/google")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AutenticacaoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LoginComGoogle([FromBody] GoogleLoginRequestDTO request)
    {
        if (string.IsNullOrWhiteSpace(request.GoogleIdToken))
            return BadRequest(new { mensagem = "O token do Google é obrigatório." });

        try
        {
            var resultado = await _autenticacaoService.LoginComGoogleAsync(request.GoogleIdToken);
            return Ok(resultado);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado no login com Google.");
            return StatusCode(500, new { mensagem = ex.Message });
        }
    }

    [HttpPost("login/externo")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AutenticacaoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LoginComExterno([FromBody] AutenticaoUsuarioRequestDTO request)
    {
        _logger.LogInformation("Tentativa de login de novo usuário com email externo: {Email}", request.Email);

        var authResponse = await _autenticacaoService.LoginEmailExternoAsync(request);

        if (authResponse == null)
        {
            // Isso pode ser um e-mail já existente ou outra falha de registro
            return BadRequest("Não foi possível fazer o login do usuário. O e-mail pode já estar em uso.");
        }

        return Ok(authResponse);
    }

    /// <summary>
    /// Retorna os dados do usuário autenticado extraídos do JWT.
    /// Use este endpoint para verificar se o token está válido e funcional.
    /// </summary>
    [HttpGet("perfil")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult ObterPerfil()
    {
        // Demonstra como extrair claims do token em qualquer controller
        var usuarioId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                     ?? User.FindFirst("sub")?.Value;
        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
                 ?? User.FindFirst("email")?.Value;
        var nome = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
                ?? User.FindFirst("name")?.Value;
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

        return Ok(new
        {
            usuarioId,
            email,
            nome,
            role,
            tokenValido = true
        });
    }

    /// <summary>
    /// Endpoint de teste para validar autorização por role.
    /// Apenas usuários com TipoUsuario = Administrador conseguem acessar.
    /// Com outro tipo de usuário, retorna 403 Forbidden.
    /// </summary>
    [HttpGet("somente-administrador")]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult SomenteAdministrador()
    {
        return Ok(new { mensagem = "Acesso confirmado. Você é Administrador." });
    }
}