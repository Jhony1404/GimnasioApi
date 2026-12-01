using System.Security.Claims;
using GimnasioApi.Exceptions;

namespace GimnasioApi.Security;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Obtiene el UserId (claim "sub") del token JWT.</summary>
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirst(CustomClaims.Sub)?.Value;
        if (!int.TryParse(value, out var userId))
            throw new UnauthorizedException("El token no contiene un identificador de usuario válido.");
        return userId;
    }

    public static bool EsAdmin(this ClaimsPrincipal user) => user.IsInRole(Roles.Admin);
}
