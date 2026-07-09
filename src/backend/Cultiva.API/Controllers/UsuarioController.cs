using Cultiva.API.Application.DTOs.Auth;
using Cultiva.API.Application.Services;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Cultiva.API.Controllers;

[ApiController]
[Route("[controller]")]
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
    [HttpPost("novo-usuario")]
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
            TipoUsuario = usuarioDto.TipoUsuario.Value,
            Ativo = true,
            AvatarUrl = usuarioDto.AvatarUrl,
            Cargo = usuarioDto.Cargo,  
            Celular = usuarioDto.Celular,
            Departamento = usuarioDto.Departamento,
            EmpresaId = usuarioDto.EmpresaId,
            Facebook = usuarioDto.Facebook,
            Genero = usuarioDto.Genero.Value,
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

        var usuarioResponse = MapToUsuarioDTO(usuarioCriado);

        return CreatedAtAction(nameof(ObterUsuarioPorId), new { id = usuarioCriado.Id }, usuarioResponse);
    }

    /// <summary>
    /// Cria um novo usuário.
    /// </summary>
    /// <param name="usuarioDto">Dados do usuário a ser criado, incluindo a senha.</param>
    /// <returns>O usuário criado ou um erro se o email já existir.</returns>
    [HttpPatch("atualizar-usuario")]
    [ProducesResponseType(StatusCodes.Status200OK)] // Sucesso na atualização
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AtualizarUsuario([FromBody] UsuarioRequestDTO usuarioDto)
    {
        int vTipoUsuario = usuarioDto.TipoUsuario.HasValue ? (int)usuarioDto.TipoUsuario.Value : 0;
        int vGenero = usuarioDto.Genero.HasValue ? (int)usuarioDto.Genero.Value : 0;

        var novoUsuario = new Usuario
        {
            Id = usuarioDto.Id,
            Nome = usuarioDto.Nome,
            Email = usuarioDto.Email,
            CPF = usuarioDto.CPF,
            TipoUsuario = (TipoUsuario)vTipoUsuario,
            Ativo = true,
            AvatarUrl = usuarioDto.AvatarUrl,
            Cargo = usuarioDto.Cargo,
            Celular = usuarioDto.Celular,
            Departamento = usuarioDto.Departamento,
            EmpresaId = usuarioDto.EmpresaId,
            Facebook = usuarioDto.Facebook,
            Genero = (Genero)vGenero,
            Instagram = usuarioDto.Instagram,
            UsuarioGoogle = true,
            Linkedin = usuarioDto.Linkedin,
            NomeSocial = usuarioDto.NomeSocial,
            RG = usuarioDto.RG,
            OrgaoEmissor = usuarioDto.OrgaoEmissor,
            Whatsapp = usuarioDto.Whatsapp
        };

        var usuarioCriado = await _usuarioService.AtualizarUsuarioAsync(novoUsuario);

        if (!usuarioCriado)
        {
            return NotFound(new { mensagem = $"Usuário não atualizado." });
        }

        return Ok(new { mensagem = $"Usuário atualizado com sucesso." });
    }

    /// <summary>
    /// Obtém um usuário pelo ID.
    /// </summary>
    /// <param name="id">ID do usuário.</param>
    /// <returns>O usuário encontrado.</returns>
    [HttpGet("obter-usuario-por-id/{id}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AutenticacaoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UsuarioResponseDTO>> ObterUsuarioPorId(Guid id)
    {
        var usuario = await _usuarioService.ObterUsuarioPorIdAsync(id);

        if (usuario == null)
        {
            return NotFound();
        }

        var usuarioResponse = MapToUsuarioDTO(usuario);

        return Ok(usuarioResponse);
    }

    /// <summary>
    /// Obtém um usuário pelo email.
    /// </summary>
    /// <param name="email">Email do usuário.</param>
    /// <returns>O usuário encontrado.</returns>
    [HttpGet("obter-usuario-por-email/{email}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AutenticacaoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UsuarioResponseDTO>> ObterUsuarioPorEmail(string email)
    {
        var usuario = await _usuarioService.ObterUsuarioPorEmailAsync(email);

        if (usuario == null)
        {
            return NotFound();
        }

        var usuarioResponse = MapToUsuarioDTO(usuario);

        return Ok(usuarioResponse);
    }

    /// <summary>
    /// Obtém um usuário por cpf.
    /// </summary>
    /// <param cpf="cpf">CPF do usuário.</param>
    /// <returns>O usuário encontrado.</returns>
    [HttpGet("obter-usuario-por-cpf/{cpf}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AutenticacaoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UsuarioResponseDTO>> ObterUsuarioPorCPF(string CPF)
    {
        var usuario = await _usuarioService.ObterUsuarioPorCpfAsync(CPF);

        if (usuario == null)
        {
            return NotFound();
        }

        var usuarioResponse = MapToUsuarioDTO(usuario);

        return Ok(usuarioResponse);
    }

    /// <summary>
    /// Obtém um usuário por cpf.
    /// </summary>
    /// <param cpf="cpf">CPF do usuário.</param>
    /// <returns>O usuário encontrado.</returns>
    [HttpGet("obter-usuario-por-nome/{nome}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AutenticacaoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UsuarioResponseDTO>> ObterUsuarioPorNome(string nome)
    {
        var usuario = await _usuarioService.ObterUsuarioPorNomeAsync(nome);

        if (usuario == null)
        {
            return NotFound();
        }

        var usuarioResponse = MapToUsuarioDTO(usuario);

        return Ok(usuarioResponse);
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
    public async Task<ActionResult<IEnumerable<UsuarioResponseDTO>>> PesquisarUsuarios(
        [FromQuery] string? nome,
        [FromQuery] string? email,
        [FromQuery] string? cpf,
        [FromQuery] string? departamento,
        [FromQuery] TipoUsuario? tipoUsuario)
    {
        var usuarios = await _usuarioService.PesquisarUsuariosAsync(nome, email, cpf, departamento, tipoUsuario);

        var listaUsuariosResponse = usuarios.Select(usuario => MapToUsuarioDTO(usuario)).ToList();

        return Ok(listaUsuariosResponse);

    }

    /// <summary>
    /// Deleta um usuário pelo ID.
    /// </summary>
    /// <param name="id">ID do usuário a ser deletado.</param>
    /// <returns>Status 204 No Content se a exclusão for bem-sucedida, 404 Not Found caso contrário.</returns>
    [HttpDelete("deletar-usuario/{id}")]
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

    private UsuarioResponseDTO MapToUsuarioDTO(Usuario usuario)
    {
        return new UsuarioResponseDTO
        {
            Id = usuario.Id,
            Nome = usuario.Nome,
            NomeSocial = usuario.NomeSocial,
            CPF = usuario.CPF,
            Email = usuario.Email,
            IsLoginExterno = usuario.UsuarioGoogle,
            Departamento = usuario.Departamento,
            Cargo = usuario.Cargo,
            RG = usuario.RG,
            OrgaoEmissor = usuario.OrgaoEmissor,
            Celular = usuario.Celular,
            Whatsapp = usuario.Whatsapp,
            Instagram = usuario.Instagram,
            Facebook = usuario.Facebook,
            Linkedin = usuario.Linkedin,
            AvatarUrl = usuario.AvatarUrl,
            TipoUsuario = usuario.TipoUsuario.Value,
            Genero = usuario.Genero.Value,
            EmpresaId = usuario.EmpresaId,
            DtCriacao = usuario.DtCriacao,
            DtAtualizacao = usuario.DtAtualizacao
        };
    }   
}

