using GimnasioApi.DTOs;
using GimnasioApi.Security;
using GimnasioApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GimnasioApi.Controllers;

/// <summary>Gestión de socios y de sus membresías. Solo ADMIN.</summary>
[ApiController]
[Route("api/socios")]
[Authorize(Roles = Roles.Admin)]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
public class SociosController : ControllerBase
{
    private readonly ISocioService _socios;
    private readonly IMembresiaService _membresias;

    public SociosController(ISocioService socios, IMembresiaService membresias)
    {
        _socios = socios;
        _membresias = membresias;
    }

    /// <summary>Lista socios. Filtros opcionales: activos=true|false, buscar=texto (usuario o email).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<SocioDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<SocioDto>>> GetAll([FromQuery] bool? activos, [FromQuery] string? buscar) =>
        Ok(await _socios.GetAllAsync(activos, buscar));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(SocioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SocioDto>> GetById(int id) =>
        Ok(await _socios.GetByIdAsync(id));

    /// <summary>Registra un socio (crea su cuenta de usuario con rol SOCIO).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(SocioDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SocioDto>> Create([FromBody] SocioCreateDto dto)
    {
        var creado = await _socios.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = creado.SocioId }, creado);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(SocioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SocioDto>> Update(int id, [FromBody] SocioUpdateDto dto) =>
        Ok(await _socios.UpdateAsync(id, dto));

    /// <summary>Baja lógica del socio (IsActive = false).</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        await _socios.DesactivarAsync(id);
        return NoContent();
    }

    /// <summary>Historial de membresías del socio.</summary>
    [HttpGet("{id:int}/membresias")]
    [ProducesResponseType(typeof(List<SocioMembresiaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<SocioMembresiaDto>>> GetMembresias(int id) =>
        Ok(await _membresias.GetHistorialSocioAsync(id));

    /// <summary>Asigna (vende) una membresía al socio.</summary>
    [HttpPost("{id:int}/membresias")]
    [ProducesResponseType(typeof(SocioMembresiaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SocioMembresiaDto>> AsignarMembresia(int id, [FromBody] AsignarMembresiaDto dto)
    {
        var resultado = await _membresias.AsignarASocioAsync(id, dto);
        return CreatedAtAction(nameof(GetMembresias), new { id }, resultado);
    }

    /// <summary>Cambia el estado de una membresía del socio (ACTIVA, VENCIDA, PAUSADA, CANCELADA).</summary>
    [HttpPatch("{id:int}/membresias/{socioMembresiaId:int}/estado")]
    [ProducesResponseType(typeof(SocioMembresiaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SocioMembresiaDto>> CambiarEstado(int id, int socioMembresiaId, [FromBody] CambiarEstadoMembresiaDto dto) =>
        Ok(await _membresias.CambiarEstadoAsync(id, socioMembresiaId, dto));
}
