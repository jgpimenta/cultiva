using Cultiva.API.Application.DTOs.Auth;
using Cultiva.API.Application.Services;
using Cultiva.API.Domain.Entities;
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

    /// <summary>
    /// Cria um novo usuário.
    /// </summary>
    /// <param name="usuarioDto">Dados do usuário a ser criado, incluindo a senha.</param>
    /// <returns>O usuário criado ou um erro se o email já existir.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(UsuarioResponseDTO), StatusCodes.Status201Created)] // Sucesso na criação
    [ProducesResponseType(StatusCodes.Status400BadRequest)] // Validação do modelo falhou
    [ProducesResponseType(StatusCodes.Status409Conflict)] // Email já existe
    public async Task<ActionResult<UsuarioResponseDTO>> NovoUsuario([FromBody] UsuarioRequestDTO usuarioDto)
    {
        var novoUsuario = new Usuario
        {
            Nome = usuarioDto.Nome,
            Email = usuarioDto.Email,
            CPF = usuarioDto.CPF,
            TipoUsuario = usuarioDto.TipoUsuario,
            Ativo = true,
            AvatarUrl = usuarioDto.AvatarUrl,
            Cargo = usuarioDto.Cargo,  
            Celular = usuarioDto.Celular,
            Departamento = usuarioDto.Departamento,
            EmpresaId = usuarioDto.EmpresaId,
            Facebook = usuarioDto.Facebook,
            Genero = usuarioDto.Genero,
            Instagram = usuarioDto.Instagram,
            UsuarioGoogle = true,
            Linkedin = usuarioDto.Linkedin,
            NomeSocial = usuarioDto.NomeSocial,
            RG = usuarioDto.RG,
            OrgaoEmissor = usuarioDto.OrgaoEmissor,
            Whatsapp = usuarioDto.Whatsapp
        };

        var usuarioCriado = await _usuarioService.NovoUsuarioAsync(novoUsuario, usuarioDto.Password);

        if (usuarioCriado == null)
        {
            return Conflict("Já existe um usuário com este email.");
        }

        var usuarioResponse = new UsuarioResponseDTO
        {
            Id = usuarioCriado.Id,
            Nome = usuarioCriado.Nome,
            NomeSocial = usuarioCriado.NomeSocial,
            CPF = usuarioCriado.CPF,
            Email = usuarioCriado.Email,
            EmailConfirmado = usuarioCriado.EmailConfirmado,
            IsLoginExterno = usuarioCriado.UsuarioGoogle,
            Departamento = usuarioCriado.Departamento,
            Cargo = usuarioCriado.Cargo,
            RG = usuarioCriado.RG,
            OrgaoEmissor = usuarioCriado.OrgaoEmissor,
            Celular = usuarioCriado.Celular,
            Whatsapp = usuarioCriado.Whatsapp,
            Instagram = usuarioCriado.Instagram,
            Facebook = usuarioCriado.Facebook,
            Linkedin = usuarioCriado.Linkedin,
            AvatarUrl = usuarioCriado.AvatarUrl,
            TipoUsuario = usuarioCriado.TipoUsuario,
            Genero = usuarioCriado.Genero,
            EmpresaId = usuarioCriado.EmpresaId,
            DtCriacao = usuarioCriado.DtCriacao,
            DtAtualizacao = usuarioCriado.DtAtualizacao
        };

        return CreatedAtAction(nameof(ObterUsuarioPorId), new { id = usuarioCriado.Id }, usuarioResponse);
    }

    /// <summary>
    /// Obtém um usuário pelo ID.
    /// </summary>
    /// <param name="id">ID do usuário.</param>
    /// <returns>O usuário encontrado.</returns>
    [HttpGet("{id}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AutenticacaoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Usuario>> ObterUsuarioPorId(Guid id)
    {
        var usuario = await _usuarioService.ObterUsuarioPorIdAsync(id);

        if (usuario == null)
        {
            return NotFound();
        }

        return Ok(usuario);
    }

    /// <summary>
    /// Obtém um usuário pelo email.
    /// </summary>
    /// <param name="email">Email do usuário.</param>
    /// <returns>O usuário encontrado.</returns>
    [HttpGet("por-email/{email}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AutenticacaoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Usuario>> ObterUsuarioPorEmail(string email)
    {
        var usuario = await _usuarioService.ObterUsuarioPorEmailAsync(email);

        if (usuario == null)
        {
            return NotFound();
        }

        return Ok(usuario);
    }

    /// <summary>
    /// Deleta um usuário pelo ID.
    /// </summary>
    /// <param name="id">ID do usuário a ser deletado.</param>
    /// <returns>Status 204 No Content se a exclusão for bem-sucedida, 404 Not Found caso contrário.</returns>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletarUsuario(Guid id)
    {
        _logger.LogInformation("Recebida requisição para deletar usuário com ID: {UsuarioId}", id);

        var sucesso = await _usuarioService.DeletarUsuarioAsync(id);

        if (!sucesso)
        {
            _logger.LogWarning("Usuário com ID {UsuarioId} não encontrado para exclusão.", id);
            return NotFound(); // Retorna 404 Not Found se o usuário não existir
        }

        _logger.LogInformation("Usuário com ID {UsuarioId} deletado com sucesso.", id);
        return NoContent(); // Retorna 204 No Content para indicar sucesso sem corpo de resposta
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

