using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GimnasioApi.Models;
using GimnasioApi.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace GimnasioApi.Services;

public interface ITokenService
{
    (string Token, DateTime ExpiraEnUtc) GenerarToken(User user, IEnumerable<string> roles);
}

/// <summary>Genera JWT firmados con HMAC-SHA256 (autenticación sin estado).</summary>
public class TokenService : ITokenService
{
    private readonly JwtSettings _jwt;

    public TokenService(IOptions<JwtSettings> jwtOptions)
    {
        _jwt = jwtOptions.Value;
    }

    public (string Token, DateTime ExpiraEnUtc) GenerarToken(User user, IEnumerable<string> roles)
    {
        var claims = new List<Claim>
        {
            new(CustomClaims.Sub, user.UserId.ToString()),
            new(CustomClaims.UserName, user.UserName),
            new(CustomClaims.Email, user.Email),
            new(CustomClaims.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in roles.Distinct())
            claims.Add(new Claim(CustomClaims.Role, role));

        if (user.Socio != null)
            claims.Add(new Claim(CustomClaims.SocioId, user.Socio.SocioId.ToString()));
        if (user.Entrenadore != null)
            claims.Add(new Claim(CustomClaims.EntrenadorId, user.Entrenadore.EntrenadorId.ToString()));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;
        var expira = now.AddMinutes(_jwt.ExpirationMinutes);

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            notBefore: now,
            expires: expira,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expira);
    }
}
