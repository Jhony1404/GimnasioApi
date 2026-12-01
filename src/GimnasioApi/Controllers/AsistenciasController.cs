using GimnasioApi.DTOs;
using GimnasioApi.Security;
using GimnasioApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GimnasioApi.Controllers;

/// <summary>
/// Control de asistencias (check-in / check-out). ADMIN y ENTRENADOR.
/// Un ENTRENADOR solo puede registrar y consultar asistencias de sus socios asignados.
/// </summary>
[ApiController]
[Route("api/asistencias")]
[Authorize(Roles = Roles.AdminOEntrenador)]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
public class AsistenciasController : ControllerBase
{
    private readonly IAsistenciaService _asistencias;

    public AsistenciasController(IAsistenciaService asistencias)
    {
        _asistencias = asistencias;
    }

    /// <summary>Consulta asistencias. Filtros: socioId, desde, hasta (yyyy-MM-dd).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<AsistenciaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AsistenciaDto>>> Buscar([FromQuery] int? socioId, [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta) =>
        Ok(await _asistencias.BuscarAsync(socioId, desde, hasta, User.GetUserId(), User.EsAdmin()));

    /// <summary>Registra la entrada de un socio (requiere membresía vigente).</summary>
    [HttpPost("check-in")]
    [ProducesResponseType(typeof(AsistenciaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AsistenciaDto>> CheckIn([FromBody] CheckInDto dto)
    {
        var asistencia = await _asistencias.CheckInAsync(dto, User.GetUserId(), User.EsAdmin());
        return StatusCode(StatusCodes.Status201Created, asistencia);
    }

    /// <summary>Registra la salida de una asistencia abierta.</summary>
    [HttpPut("{id:int}/check-out")]
    [ProducesResponseType(typeof(AsistenciaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AsistenciaDto>> CheckOut(int id, [FromBody] CheckOutDto? dto) =>
        Ok(await _asistencias.CheckOutAsync(id, dto ?? new CheckOutDto(), User.GetUserId(), User.EsAdmin()));
}
