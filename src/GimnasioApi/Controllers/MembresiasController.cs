using GimnasioApi.DTOs;
using GimnasioApi.Security;
using GimnasioApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GimnasioApi.Controllers;

/// <summary>Catálogo de membresías. Lectura: cualquier usuario autenticado. Escritura: solo ADMIN.</summary>
[ApiController]
[Route("api/membresias")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public class MembresiasController : ControllerBase
{
    private readonly IMembresiaService _membresias;

    public MembresiasController(IMembresiaService membresias)
    {
        _membresias = membresias;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<MembresiaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<MembresiaDto>>> GetAll([FromQuery] bool? activas) =>
        Ok(await _membresias.GetAllAsync(activas));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MembresiaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MembresiaDto>> GetById(int id) =>
        Ok(await _membresias.GetByIdAsync(id));

    /// <summary>Registra una membresía. Solo ADMIN.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(MembresiaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MembresiaDto>> Create([FromBody] MembresiaCreateDto dto)
    {
        var creada = await _membresias.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = creada.MembresiaId }, creada);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(MembresiaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<MembresiaDto>> Update(int id, [FromBody] MembresiaUpdateDto dto) =>
        Ok(await _membresias.UpdateAsync(id, dto));

    /// <summary>Baja lógica de la membresía.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(int id)
    {
        await _membresias.DesactivarAsync(id);
        return NoContent();
    }
}
