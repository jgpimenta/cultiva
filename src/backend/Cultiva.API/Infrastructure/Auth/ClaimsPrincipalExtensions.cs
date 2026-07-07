using System.Security.Claims;

namespace Cultiva.API.Infrastructure.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Retorna o ID do usuário logado a partir do claim "sub" do JWT.
    /// Use em controllers: var id = User.ObterUsuarioId();
    /// </summary>
    public static Guid ObterUsuarioId(this ClaimsPrincipal user)
    {
        var valor = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                 ?? user.FindFirst("sub")?.Value
                 ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        if (!Guid.TryParse(valor, out var id))
            throw new UnauthorizedAccessException("ID de usuário inválido no token.");

        return id;
    }

    public static string ObterEmail(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.Email)?.Value
            ?? user.FindFirst("email")?.Value
            ?? string.Empty;
    }

    public static string ObterNome(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.Name)?.Value
            ?? user.FindFirst("name")?.Value
            ?? string.Empty;
    }

    public static string ObterWhatsApp(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.MobilePhone)?.Value
            ?? user.FindFirst("phonenumber")?.Value
            ?? string.Empty;
    }

    public static bool EhAdministrador(this ClaimsPrincipal user)
        => user.IsInRole("Administrador");

    public static bool EhGestorOuSuperior(this ClaimsPrincipal user)
        => user.IsInRole("Administrador") || user.IsInRole("Gestor");
}
