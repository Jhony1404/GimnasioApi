using GimnasioApi.DTOs;
using GimnasioApi.Security;
using GimnasioApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GimnasioApi.Controllers;

/// <summary>
/// Endpoints del SOCIO autenticado: solo ve su propia información.
/// El socio se identifica por el token (claim "sub"), nunca por un id enviado en la URL.
/// </summary>
[ApiController]
[Route("api/mi-cuenta")]
[Authorize(Roles = Roles.Socio)]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
public class MiCuentaController : ControllerBase
{
    private readonly ISocioService _socios;
    private readonly IAsistenciaService _asistencias;
    private readonly IRutinaService _rutinas;
    private readonly IMembresiaService _membresias;
    private readonly IAccesoService _acceso;

    public MiCuentaController(ISocioService socios, IAsistenciaService asistencias, IRutinaService rutinas,
        IMembresiaService membresias, IAccesoService acceso)
    {
        _socios = socios;
        _asistencias = asistencias;
        _rutinas = rutinas;
        _membresias = membresias;
        _acceso = acceso;
    }

    [HttpGet("perfil")]
    [ProducesResponseType(typeof(SocioDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SocioDto>> Perfil() =>
        Ok(await _socios.GetPerfilAsync(User.GetUserId()));

    /// <summary>Historial de asistencias del socio. Filtros opcionales desde/hasta (yyyy-MM-dd).</summary>
    [HttpGet("asistencias")]
    [ProducesResponseType(typeof(List<AsistenciaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AsistenciaDto>>> MisAsistencias([FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta) =>
        Ok(await _asistencias.GetMisAsistenciasAsync(User.GetUserId(), desde, hasta));

    /// <summary>Plan de entrenamiento activo del socio.</summary>
    [HttpGet("plan")]
    [ProducesResponseType(typeof(RutinaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RutinaDto>> MiPlan() =>
        Ok(await _rutinas.GetMiPlanAsync(User.GetUserId()));

    /// <summary>Historial de rutinas del socio.</summary>
    [HttpGet("rutinas")]
    [ProducesResponseType(typeof(List<RutinaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RutinaDto>>> MisRutinas() =>
        Ok(await _rutinas.GetMisRutinasAsync(User.GetUserId()));

    /// <summary>Historial de membresías del socio.</summary>
    [HttpGet("membresias")]
    [ProducesResponseType(typeof(List<SocioMembresiaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<SocioMembresiaDto>>> MisMembresias()
    {
        var socio = await _acceso.GetSocioActualAsync(User.GetUserId());
        return Ok(await _membresias.GetHistorialSocioAsync(socio.SocioId));
    }
}
