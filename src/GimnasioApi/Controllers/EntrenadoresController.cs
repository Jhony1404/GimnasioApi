using GimnasioApi.DTOs;
using GimnasioApi.Security;
using GimnasioApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GimnasioApi.Controllers;

/// <summary>
/// Gestión de entrenadores (ADMIN) y consulta de socios asignados (ENTRENADOR).
/// </summary>
[ApiController]
[Route("api/entrenadores")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
public class EntrenadoresController : ControllerBase
{
    private readonly IEntrenadorService _entrenadores;

    public EntrenadoresController(IEntrenadorService entrenadores)
    {
        _entrenadores = entrenadores;
    }

    // ---------------------------- ADMIN ----------------------------

    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(List<EntrenadorDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<EntrenadorDto>>> GetAll([FromQuery] bool? activos) =>
        Ok(await _entrenadores.GetAllAsync(activos));

    [HttpGet("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(EntrenadorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EntrenadorDto>> GetById(int id) =>
        Ok(await _entrenadores.GetByIdAsync(id));

    /// <summary>Registra un entrenador (crea su cuenta con rol ENTRENADOR). Solo ADMIN.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(EntrenadorDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EntrenadorDto>> Create([FromBody] EntrenadorCreateDto dto)
    {
        var creado = await _entrenadores.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = creado.EntrenadorId }, creado);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(EntrenadorDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<EntrenadorDto>> Update(int id, [FromBody] EntrenadorUpdateDto dto) =>
        Ok(await _entrenadores.UpdateAsync(id, dto));

    /// <summary>Baja lógica del entrenador.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id)
    {
        await _entrenadores.DesactivarAsync(id);
        return NoContent();
    }

    /// <summary>Asigna un socio al entrenador.</summary>
    [HttpPost("{id:int}/socios/{socioId:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(AsignacionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AsignacionDto>> AsignarSocio(int id, int socioId) =>
        Ok(await _entrenadores.AsignarSocioAsync(id, socioId));

    /// <summary>Quita la asignación de un socio al entrenador.</summary>
    [HttpDelete("{id:int}/socios/{socioId:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DesasignarSocio(int id, int socioId)
    {
        await _entrenadores.DesasignarSocioAsync(id, socioId);
        return NoContent();
    }

    [HttpGet("{id:int}/socios")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(List<SocioDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<SocioDto>>> GetSociosDeEntrenador(int id) =>
        Ok(await _entrenadores.GetSociosAsignadosAsync(id));

    // -------------------------- ENTRENADOR --------------------------

    /// <summary>Socios asignados al entrenador autenticado.</summary>
    [HttpGet("mis-socios")]
    [Authorize(Roles = Roles.Entrenador)]
    [ProducesResponseType(typeof(List<SocioDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<SocioDto>>> GetMisSocios() =>
        Ok(await _entrenadores.GetMisSociosAsync(User.GetUserId()));

    /// <summary>Detalle de un socio asignado al entrenador autenticado.</summary>
    [HttpGet("mis-socios/{socioId:int}")]
    [Authorize(Roles = Roles.Entrenador)]
    [ProducesResponseType(typeof(SocioDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SocioDto>> GetMiSocio(int socioId) =>
        Ok(await _entrenadores.GetMiSocioAsync(User.GetUserId(), socioId));
}
