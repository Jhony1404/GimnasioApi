namespace GimnasioApi.Security;

/// <summary>Nombres de roles tal como están en dbo.Roles.</summary>
public static class Roles
{
    public const string Admin = "ADMIN";
    public const string Entrenador = "ENTRENADOR";
    public const string Socio = "SOCIO";

    /// <summary>Para [Authorize(Roles = ...)]: cualquiera de los dos.</summary>
    public const string AdminOEntrenador = Admin + "," + Entrenador;
}

/// <summary>Nombres cortos de los claims que viajan dentro del JWT.</summary>
public static class CustomClaims
{
    public const string Sub = "sub";
    public const string UserName = "unique_name";
    public const string Email = "email";
    public const string Role = "role";
    public const string Jti = "jti";
    public const string SocioId = "socioId";
    public const string EntrenadorId = "entrenadorId";
}

/// <summary>Valores válidos del CHECK de dbo.SocioMembresia.Estado.</summary>
public static class EstadosMembresia
{
    public const string Activa = "ACTIVA";
    public const string Vencida = "VENCIDA";
    public const string Pausada = "PAUSADA";
    public const string Cancelada = "CANCELADA";
}
