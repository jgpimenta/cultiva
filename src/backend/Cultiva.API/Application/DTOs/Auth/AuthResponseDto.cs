namespace Cultiva.API.Application.DTOs.Auth;

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime Expiracao { get; set; }
    public UsuarioAutenticadoDto Usuario { get; set; } = null!;
}

public class UsuarioAutenticadoDto
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? NomeSocial { get; set; }
    public string Email { get; set; } = string.Empty;
    public string TipoUsuario { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public bool PrecisaCompletarPerfil { get; set; } // CPF ainda não preenchido
}
