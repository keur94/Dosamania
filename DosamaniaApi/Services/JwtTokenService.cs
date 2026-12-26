using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DosamaniaApi.Models;
using Microsoft.IdentityModel.Tokens;

namespace DosamaniaApi.Services;

public class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _config;

    public JwtTokenService(IConfiguration config)
    {
        _config = config;
    }

    public string GenerateToken(User user, out DateTime expiresAt)
    {
        var secretKey = _config["Jwt:Key"] ?? "DosamaniaSuperSecretKeyForJwtAuthentication2026!#SecureTokenKey";
        var issuer = _config["Jwt:Issuer"] ?? "DosamaniaApi";
        var audience = _config["Jwt:Audience"] ?? "DosamaniaApp";

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        expiresAt = DateTime.UtcNow.AddDays(1); // 24-hour expiration (1 day auto-logout)

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role),
            new("role", user.Role),
            new("username", user.Username)
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expiresAt,
            Issuer = issuer,
            Audience = audience,
            SigningCredentials = creds
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
