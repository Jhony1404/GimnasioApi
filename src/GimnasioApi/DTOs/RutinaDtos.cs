using System.ComponentModel.DataAnnotations;

namespace GimnasioApi.DTOs;

public class EjercicioCreateDto
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(400)]
    public string? Descripcion { get; set; }

    [StringLength(60)]
    public string? GrupoMuscular { get; set; }
}

public class EjercicioDto
{
    public int EjercicioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? GrupoMuscular { get; set; }
    public bool IsActive { get; set; }
}

public class RutinaEjercicioItemDto
{
    [Range(1, int.MaxValue, ErrorMessage = "EjercicioId es obligatorio.")]
    public int EjercicioId { get; set; }

    [Range(1, 100, ErrorMessage = "El orden debe estar entre 1 y 100.")]
    public int Orden { get; set; }

    [Range(1, 50, ErrorMessage = "Las series deben estar entre 1 y 50.")]
    public int? Series { get; set; }

    [Range(1, 500, ErrorMessage = "Las repeticiones deben estar entre 1 y 500.")]
    public int? Repeticiones { get; set; }

    [Range(0, 1000, ErrorMessage = "El peso objetivo debe estar entre 0 y 1000 kg.")]
    public decimal? PesoObjetivoKg { get; set; }

    [Range(0, 36000, ErrorMessage = "La duración no es válida.")]
    public int? DuracionSegundos { get; set; }

    [Range(0, 3600, ErrorMessage = "El descanso no es válido.")]
    public int? DescansoSegundos { get; set; }

    [StringLength(250)]
    public string? Notas { get; set; }
}

public class RutinaCreateDto
{
    [Range(1, int.MaxValue, ErrorMessage = "SocioId es obligatorio.")]
    public int SocioId { get; set; }

    /// <summary>Solo lo usa ADMIN. Para ENTRENADOR se toma del token.</summary>
    public int? EntrenadorId { get; set; }

    [Required(ErrorMessage = "El nombre de la rutina es obligatorio.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Objetivo { get; set; }

    public DateOnly? FechaInicio { get; set; }

    public DateOnly? FechaFin { get; set; }

    [Required(ErrorMessage = "Debe enviar al menos un ejercicio.")]
    [MinLength(1, ErrorMessage = "Debe enviar al menos un ejercicio.")]
    public List<RutinaEjercicioItemDto> Ejercicios { get; set; } = new();
}

public class RutinaEjercicioDto
{
    public int EjercicioId { get; set; }
    public string Ejercicio { get; set; } = string.Empty;
    public string? GrupoMuscular { get; set; }
    public int Orden { get; set; }
    public int? Series { get; set; }
    public int? Repeticiones { get; set; }
    public decimal? PesoObjetivoKg { get; set; }
    public int? DuracionSegundos { get; set; }
    public int? DescansoSegundos { get; set; }
    public string? Notas { get; set; }
}

public class RutinaDto
{
    public int RutinaId { get; set; }
    public int SocioId { get; set; }
    public string SocioUserName { get; set; } = string.Empty;
    public int? EntrenadorId { get; set; }
    public string? EntrenadorUserName { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Objetivo { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly? FechaFin { get; set; }
    public bool Activa { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<RutinaEjercicioDto> Ejercicios { get; set; } = new();
}
