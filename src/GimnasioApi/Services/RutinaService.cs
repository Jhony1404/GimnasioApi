using GimnasioApi.DTOs;
using GimnasioApi.Exceptions;
using GimnasioApi.Mappings;
using GimnasioApi.Models;
using GimnasioApi.Repositories;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Services;

public interface IRutinaService
{
    Task<RutinaDto> CreateAsync(RutinaCreateDto dto, int userId, bool esAdmin);
    Task<RutinaDto> GetByIdAsync(int rutinaId, int userId, bool esAdmin);
    Task<List<RutinaDto>> GetBySocioAsync(int socioId, int userId, bool esAdmin);
    Task<RutinaDto> GetMiPlanAsync(int userId);
    Task<List<RutinaDto>> GetMisRutinasAsync(int userId);
}

public class RutinaService : IRutinaService
{
    private readonly IRutinaRepository _rutinas;
    private readonly ISocioRepository _socios;
    private readonly IEntrenadorRepository _entrenadores;
    private readonly IRepository<Ejercicio> _ejercicios;
    private readonly IAccesoService _acceso;

    public RutinaService(IRutinaRepository rutinas, ISocioRepository socios, IEntrenadorRepository entrenadores,
        IRepository<Ejercicio> ejercicios, IAccesoService acceso)
    {
        _rutinas = rutinas;
        _socios = socios;
        _entrenadores = entrenadores;
        _ejercicios = ejercicios;
        _acceso = acceso;
    }

    public async Task<RutinaDto> CreateAsync(RutinaCreateDto dto, int userId, bool esAdmin)
    {
        var socio = await _socios.GetByIdAsync(dto.SocioId)
                    ?? throw new NotFoundException($"No existe el socio con id {dto.SocioId}.");
        if (!socio.IsActive)
            throw new BusinessRuleException("No se puede crear una rutina para un socio inactivo.");

        int? entrenadorId;
        if (esAdmin)
        {
            entrenadorId = dto.EntrenadorId;
            if (entrenadorId.HasValue && await _entrenadores.GetByIdAsync(entrenadorId.Value) is null)
                throw new NotFoundException($"No existe el entrenador con id {entrenadorId}.");
        }
        else
        {
            await _acceso.VerificarAccesoASocioAsync(dto.SocioId, userId, esAdmin: false);
            entrenadorId = (await _acceso.GetEntrenadorActualAsync(userId)).EntrenadorId;
        }

        var inicio = dto.FechaInicio ?? DateOnly.FromDateTime(DateTime.Today);
        if (dto.FechaFin.HasValue && dto.FechaFin < inicio)
            throw new BusinessRuleException("FechaFin no puede ser anterior a FechaInicio.");

        // Validar ejercicios: existentes, activos y sin repetir (PK RutinaId+EjercicioId).
        var ids = dto.Ejercicios.Select(e => e.EjercicioId).ToList();
        if (ids.Count != ids.Distinct().Count())
            throw new BusinessRuleException("Un ejercicio no puede repetirse dentro de la misma rutina.");

        var existentes = (await _ejercicios.Query()
            .Where(e => ids.Contains(e.EjercicioId) && e.IsActive)
            .Select(e => e.EjercicioId)
            .ToListAsync())
            .ToHashSet();
        var faltantes = ids.Where(id => !existentes.Contains(id)).ToList();
        if (faltantes.Count > 0)
            throw new BusinessRuleException($"Ejercicios inexistentes o inactivos: {string.Join(", ", faltantes)}.");

        // Un socio tiene un solo plan activo: la nueva rutina reemplaza a la anterior.
        await _rutinas.DesactivarRutinasActivasAsync(dto.SocioId);

        var rutina = new Rutina
        {
            SocioId = dto.SocioId,
            EntrenadorId = entrenadorId,
            Nombre = dto.Nombre.Trim(),
            Objetivo = dto.Objetivo,
            FechaInicio = inicio,
            FechaFin = dto.FechaFin,
            Activa = true,
            CreatedAt = DateTime.Now
        };

        foreach (var item in dto.Ejercicios)
        {
            rutina.RutinaEjercicios.Add(new RutinaEjercicio
            {
                EjercicioId = item.EjercicioId,
                Orden = item.Orden,
                Series = item.Series,
                Repeticiones = item.Repeticiones,
                PesoObjetivoKg = item.PesoObjetivoKg,
                DuracionSegundos = item.DuracionSegundos,
                DescansoSegundos = item.DescansoSegundos,
                Notas = item.Notas
            });
        }

        await _rutinas.AddAsync(rutina);
        await _rutinas.SaveChangesAsync();

        return (await _rutinas.GetDetalleByIdAsync(rutina.RutinaId))!.ToDto();
    }

    public async Task<RutinaDto> GetByIdAsync(int rutinaId, int userId, bool esAdmin)
    {
        var rutina = await _rutinas.GetDetalleByIdAsync(rutinaId)
                     ?? throw new NotFoundException($"No existe la rutina con id {rutinaId}.");
        await _acceso.VerificarAccesoASocioAsync(rutina.SocioId, userId, esAdmin);
        return rutina.ToDto();
    }

    public async Task<List<RutinaDto>> GetBySocioAsync(int socioId, int userId, bool esAdmin)
    {
        _ = await _socios.GetByIdAsync(socioId)
            ?? throw new NotFoundException($"No existe el socio con id {socioId}.");
        await _acceso.VerificarAccesoASocioAsync(socioId, userId, esAdmin);
        return (await _rutinas.GetBySocioAsync(socioId)).Select(r => r.ToDto()).ToList();
    }

    public async Task<RutinaDto> GetMiPlanAsync(int userId)
    {
        var socio = await _acceso.GetSocioActualAsync(userId);
        var rutina = await _rutinas.GetActivaBySocioAsync(socio.SocioId)
                     ?? throw new NotFoundException("Aún no tienes un plan de entrenamiento activo.");
        return rutina.ToDto();
    }

    public async Task<List<RutinaDto>> GetMisRutinasAsync(int userId)
    {
        var socio = await _acceso.GetSocioActualAsync(userId);
        return (await _rutinas.GetBySocioAsync(socio.SocioId)).Select(r => r.ToDto()).ToList();
    }
}
