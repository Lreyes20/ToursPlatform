using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using ToursPlatform.Models;

namespace ToursPlatform.Services;

public sealed class JwtApiService(IConfiguration config)
{
    public TokenApiResponse GenerarToken(ApplicationUser user, IList<string> roles)
    {
        var issuer = config["Jwt:Issuer"] ?? "ToursPlatform";
        var audience = config["Jwt:Audience"] ?? "ToursPlatform.Clients";
        var secret = config["Jwt:SecretKey"] ?? throw new InvalidOperationException("Falta Jwt:SecretKey.");
        var minutes = config.GetValue("Jwt:AccessTokenMinutes", 60);

        var expira = DateTime.UtcNow.AddMinutes(minutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.NombreCompleto)
        };
        foreach (var r in roles) claims.Add(new Claim(ClaimTypes.Role, r));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(issuer, audience, claims, DateTime.UtcNow, expira, creds);
        return new TokenApiResponse
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiraEnUtc = expira,
            Email = user.Email ?? "",
            NombreCompleto = user.NombreCompleto,
            Roles = roles.ToList()
        };
    }
}
