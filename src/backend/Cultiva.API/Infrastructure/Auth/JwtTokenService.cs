using Cultiva.API.Domain.Enums;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Cultiva.API.Infrastructure.Auth;

public class JwtTokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    /// <summary>Nome do claim com a versão do token (ver <see cref="Domain.Entities.Usuario.VersaoToken"/>).</summary>
    public const string ClaimVersaoToken = "ver";

    public string GerarToken(Domain.Entities.Usuario usuario)
        => GerarToken(usuario.Id, usuario.Email, usuario.Nome, usuario.Whatsapp ?? string.Empty,
                      usuario.TipoUsuario ?? TipoUsuario.Colaborador, usuario.VersaoToken);

    public string GerarToken(Guid usuarioId, string email, string nome, string whatsapp, TipoUsuario tipoUsuario, int versaoToken)
    {
        var secretKey = _configuration["Jwt:SecretKey"] ?? throw new InvalidOperationException("Jwt:SecretKey não configurada.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var expiracao = DateTime.UtcNow.AddHours(int.Parse(_configuration["Jwt:ExpirationHours"] ?? "8"));

        // Os claims são as informações que ficam dentro do token JWT.
        // Qualquer controller pode acessá-los via User.FindFirst(...).
        var claims = new List<Claim>
        {
            // "sub" é o identificador do usuário — padrão JWT
            new(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Name, nome),
            new(JwtRegisteredClaimNames.PhoneNumber, whatsapp ?? string.Empty),
            // ClaimTypes.Role é o claim que o [Authorize(Roles = "...")] lê
            new(ClaimTypes.Role, tipoUsuario.ToString()),
            new(ClaimVersaoToken, versaoToken.ToString(), ClaimValueTypes.Integer32),
            // Jti é um ID único para o token — útil para revogação futura
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Exp, JwtRegisteredClaimNames.Exp, new DateTimeOffset(expiracao).ToUnixTimeSeconds().ToString()),
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiracao,
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public DateTime CalcularExpiracao()
    {
        var horas = int.Parse(_configuration["Jwt:ExpirationHours"] ?? "8");
        return DateTime.UtcNow.AddHours(horas);
    }
}
