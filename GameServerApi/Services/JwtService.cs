using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GameServerApi.Models;
using Microsoft.IdentityModel.Tokens;

namespace GameServerApi.Services;

public class JwtService
{
    // Émetteur et audience : les mêmes valeurs servent à valider les tokens dans Program.cs
    public const string ISSUER = "GameServerApi";
    public const string AUDIENCE = "GameServerApiClient";
    private const int TOKEN_DURATION_MINUTES = 60;

    private readonly string _key;

    public JwtService(IConfiguration configuration)
    {
        // En développement : appsettings.Development.json ; en production : variable d'environnement JWTKey
        _key = configuration["JWTKey"]
            ?? throw new InvalidOperationException("La variable de configuration JWTKey est manquante.");
    }

    public string GenerateToken(User user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            // Nom du rôle ("Admin" ou "User") : c'est lui que compare [Authorize(Roles = "Admin")]
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: ISSUER,
            audience: AUDIENCE,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(TOKEN_DURATION_MINUTES),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
