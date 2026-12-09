using System.ComponentModel.DataAnnotations;

namespace Cultiva.API.Application.DTOs;

/// <summary>Usuário como aparece na tela de usuários do superadministrador.</summary>
public class UsuarioGestaoDTO
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool Administrador { get; set; }
    public bool Ativo { get; set; }
    /// <summary>true depois do primeiro login com o Google.</summary>
    public bool JaEntrou { get; set; }
    public string? AvatarUrl { get; set; }
    public DateTime DtCriacao { get; set; }
}

public class CadastrarUsuarioDTO
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(200, ErrorMessage = "O nome pode ter no máximo 200 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    public bool Administrador { get; set; }
}

public class AtualizarUsuarioDTO
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(200, ErrorMessage = "O nome pode ter no máximo 200 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    public bool Administrador { get; set; }
}

public class AlterarAtivoUsuarioDTO
{
    public bool Ativo { get; set; }
}
