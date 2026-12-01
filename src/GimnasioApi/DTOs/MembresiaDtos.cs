using System.ComponentModel.DataAnnotations;

namespace GimnasioApi.DTOs;

public class MembresiaCreateDto
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Descripcion { get; set; }

    [Range(1, 3650, ErrorMessage = "La duración debe estar entre 1 y 3650 días.")]
    public int DuracionDias { get; set; }

    [Range(0, 99999999, ErrorMessage = "El precio no puede ser negativo.")]
    public decimal Precio { get; set; }

    public bool EsRenovable { get; set; } = true;
}

public class MembresiaUpdateDto
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Descripcion { get; set; }

    [Range(1, 3650, ErrorMessage = "La duración debe estar entre 1 y 3650 días.")]
    public int DuracionDias { get; set; }

    [Range(0, 99999999, ErrorMessage = "El precio no puede ser negativo.")]
    public decimal Precio { get; set; }

    public bool EsRenovable { get; set; } = true;

    public bool IsActive { get; set; } = true;
}

public class MembresiaDto
{
    public int MembresiaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int DuracionDias { get; set; }
    public decimal Precio { get; set; }
    public bool EsRenovable { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>Asignar (vender) una membresía a un socio.</summary>
public class AsignarMembresiaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "MembresiaId es obligatorio.")]
    public int MembresiaId { get; set; }

    /// <summary>Si no se envía, se usa la fecha de hoy.</summary>
    public DateOnly? FechaInicio { get; set; }

    /// <summary>Si no se envía, se usa el precio de la membresía.</summary>
    [Range(0, 99999999, ErrorMessage = "El monto pagado no puede ser negativo.")]
    public decimal? MontoPagado { get; set; }

    [StringLength(300)]
    public string? Notas { get; set; }
}

public class CambiarEstadoMembresiaDto
{
    [Required(ErrorMessage = "El estado es obligatorio.")]
    [RegularExpression("^(ACTIVA|VENCIDA|PAUSADA|CANCELADA)$",
        ErrorMessage = "Estado debe ser ACTIVA, VENCIDA, PAUSADA o CANCELADA.")]
    public string Estado { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Notas { get; set; }
}

public class SocioMembresiaDto
{
    public int SocioMembresiaId { get; set; }
    public int SocioId { get; set; }
    public int MembresiaId { get; set; }
    public string Membresia { get; set; } = string.Empty;
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }
    public string Estado { get; set; } = string.Empty;
    public bool Vigente { get; set; }
    public int DiasRestantes { get; set; }
    public decimal MontoPagado { get; set; }
    public string? Notas { get; set; }
    public DateTime CreatedAt { get; set; }
}
