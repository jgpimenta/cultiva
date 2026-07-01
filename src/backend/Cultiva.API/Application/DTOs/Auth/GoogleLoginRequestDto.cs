using System.ComponentModel.DataAnnotations;

namespace Cultiva.API.Application.DTOs.Auth;

public class GoogleLoginRequestDTO
{
    /// <summary>
    /// Token ID retornado pelo Google após o usuário fazer login.
    /// No Angular, a biblioteca @abacritt/angularx-social-login
    /// retorna esse valor automaticamente no campo idToken do objeto SocialUser.
    /// Para testes via Swagger, use o OAuth2 Playground do Google
    /// em developers.google.com/oauthplayground para obter um token válido.
    /// </summary>
    [Required(ErrorMessage = "O token do Google é obrigatório.")]
    [StringLength(2000, MinimumLength = 10)]
    public string GoogleIdToken { get; set; } = string.Empty;
}
