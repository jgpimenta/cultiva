namespace Cultiva.API.Application.DTOs.Auth;

public class GoogleLoginRequestDto
{
    /// <summary>
    /// Token ID retornado pelo Google após o usuário fazer login.
    /// No Angular, a biblioteca @abacritt/angularx-social-login
    /// retorna esse valor automaticamente no campo idToken do objeto SocialUser.
    /// Para testes via Swagger, use o OAuth2 Playground do Google
    /// em developers.google.com/oauthplayground para obter um token válido.
    /// </summary>
    public string GoogleIdToken { get; set; } = string.Empty;
}
