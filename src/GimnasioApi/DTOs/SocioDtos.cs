using System.ComponentModel.DataAnnotations;

namespace GimnasioApi.DTOs;

public class SocioCreateDto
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

    public DateOnly? FechaNacimiento { get; set; }

    [RegularExpression("^[MFO]$", ErrorMessage = "Género debe ser M, F u O.")]
    public string? Genero { get; set; }

    [Range(50, 260, ErrorMessage = "La altura debe estar entre 50 y 260 cm.")]
    public decimal? AlturaCm { get; set; }

    [Range(20, 400, ErrorMessage = "El peso debe estar entre 20 y 400 kg.")]
    public decimal? PesoKg { get; set; }

    [StringLength(120)]
    public string? EmergenciaNombre { get; set; }

    [Phone(ErrorMessage = "El teléfono de emergencia no es válido.")]
    [StringLength(25)]
    public string? EmergenciaTelefono { get; set; }
}

/// <summary>Actualización parcial: solo se modifican los campos enviados (no nulos).</summary>
public class SocioUpdateDto
{
    [EmailAddress(ErrorMessage = "El email no tiene un formato válido.")]
    [StringLength(256)]
    public string? Email { get; set; }

    [Phone(ErrorMessage = "El teléfono no es válido.")]
    [StringLength(25)]
    public string? PhoneNumber { get; set; }

    public DateOnly? FechaNacimiento { get; set; }

    [RegularExpression("^[MFO]$", ErrorMessage = "Género debe ser M, F u O.")]
    public string? Genero { get; set; }

    [Range(50, 260, ErrorMessage = "La altura debe estar entre 50 y 260 cm.")]
    public decimal? AlturaCm { get; set; }

    [Range(20, 400, ErrorMessage = "El peso debe estar entre 20 y 400 kg.")]
    public decimal? PesoKg { get; set; }

    [StringLength(120)]
    public string? EmergenciaNombre { get; set; }

    [Phone(ErrorMessage = "El teléfono de emergencia no es válido.")]
    [StringLength(25)]
    public string? EmergenciaTelefono { get; set; }

    public bool? IsActive { get; set; }
}

public class SocioDto
{
    public int SocioId { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public DateOnly? FechaNacimiento { get; set; }
    public string? Genero { get; set; }
    public decimal? AlturaCm { get; set; }
    public decimal? PesoKg { get; set; }
    public string? EmergenciaNombre { get; set; }
    public string? EmergenciaTelefono { get; set; }
    public DateOnly FechaRegistro { get; set; }
    public bool IsActive { get; set; }
    public string? MembresiaActual { get; set; }
    public DateOnly? MembresiaVence { get; set; }
}
