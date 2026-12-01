using System.ComponentModel.DataAnnotations;

namespace GimnasioApi.DTOs;

public class LoginRequest
{
    /// <summary>Nombre de usuario o correo electrónico.</summary>
    [Required(ErrorMessage = "El usuario o email es obligatorio.")]
    [StringLength(256)]
    public string UsuarioOEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(100)]
    public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string TipoToken { get; set; } = "Bearer";
    public DateTime ExpiraEnUtc { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public int? SocioId { get; set; }
    public int? EntrenadorId { get; set; }
}

public class UsuarioActualDto
{
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public List<string> Roles { get; set; } = new();
    public int? SocioId { get; set; }
    public int? EntrenadorId { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

public class CambiarPasswordRequest
{
    [Required(ErrorMessage = "La contraseña actual es obligatoria.")]
    public string PasswordActual { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es obligatoria.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La nueva contraseña debe tener entre 8 y 100 caracteres.")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "La contraseña debe tener al menos una mayúscula, una minúscula y un número.")]
    public string PasswordNueva { get; set; } = string.Empty;
}
