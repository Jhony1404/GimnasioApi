using System.ComponentModel.DataAnnotations;

namespace GimnasioApi.DTOs;

public class EntrenadorCreateDto
{
    [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "El nombre de usuario debe tener entre 3 y 100 caracteres.")]
    [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "El usuario solo admite letras, números, punto, guion y guion bajo.")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "El email no tiene un formato válido.")]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 100 caracteres.")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "La contraseña debe tener al menos una mayúscula, una minúscula y un número.")]
    public string Password { get; set; } = string.Empty;

    [Phone(ErrorMessage = "El teléfono no es válido.")]
    [StringLength(25)]
    public string? PhoneNumber { get; set; }

    [StringLength(120)]
    public string? Especialidad { get; set; }

    [StringLength(250)]
    public string? Certificaciones { get; set; }

    public DateOnly? FechaIngreso { get; set; }
}

/// <summary>Actualización parcial: solo se modifican los campos enviados (no nulos).</summary>
public class EntrenadorUpdateDto
{
    [EmailAddress(ErrorMessage = "El email no tiene un formato válido.")]
    [StringLength(256)]
    public string? Email { get; set; }

    [Phone(ErrorMessage = "El teléfono no es válido.")]
    [StringLength(25)]
    public string? PhoneNumber { get; set; }

    [StringLength(120)]
    public string? Especialidad { get; set; }

    [StringLength(250)]
    public string? Certificaciones { get; set; }

    public bool? IsActive { get; set; }
}

public class EntrenadorDto
{
    public int EntrenadorId { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Especialidad { get; set; }
    public string? Certificaciones { get; set; }
    public DateOnly FechaIngreso { get; set; }
    public bool IsActive { get; set; }
    public int SociosAsignados { get; set; }
}

public class AsignacionDto
{
    public int SocioId { get; set; }
    public int EntrenadorId { get; set; }
    public DateOnly FechaAsignacion { get; set; }
    public bool Activo { get; set; }
}
