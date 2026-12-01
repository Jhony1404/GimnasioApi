using System.ComponentModel.DataAnnotations;

namespace GimnasioApi.DTOs;

public class CheckInDto
{
    [Range(1, int.MaxValue, ErrorMessage = "SocioId es obligatorio.")]
    public int SocioId { get; set; }

    /// <summary>Si no se envía, se usa la fecha/hora actual del servidor.</summary>
    public DateTime? FechaHoraEntrada { get; set; }

    [StringLength(300)]
    public string? Observaciones { get; set; }
}

public class CheckOutDto
{
    /// <summary>Si no se envía, se usa la fecha/hora actual del servidor.</summary>
    public DateTime? FechaHoraSalida { get; set; }

    [StringLength(300)]
    public string? Observaciones { get; set; }
}

public class AsistenciaDto
{
    public int AsistenciaId { get; set; }
    public int SocioId { get; set; }
    public string SocioUserName { get; set; } = string.Empty;
    public DateTime FechaHoraEntrada { get; set; }
    public DateTime? FechaHoraSalida { get; set; }
    public int? DuracionMinutos { get; set; }
    public bool EnCurso { get; set; }
    public string? Observaciones { get; set; }
    public int? RegistradaPorUserId { get; set; }
    public string? RegistradaPor { get; set; }
}
