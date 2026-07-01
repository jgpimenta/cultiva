using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Application.DTOs.Auth;

public class AutenticacaoResponseDTO
{
    public string Token { get; set; } = string.Empty;
    public DateTime Expiracao { get; set; }
    public UsuarioAutenticadoDTO Usuario { get; set; } = null!;
}

public class UsuarioAutenticadoDTO
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? NomeSocial { get; set; }
    public string Email { get; set; } = string.Empty;
    public TipoUsuario TipoUsuario { get; set; }
    public string? AvatarUrl { get; set; }
    public bool PrecisaCompletarPerfil { get; set; } 
}
