using GimnasioApi.DTOs;
using GimnasioApi.Exceptions;
using GimnasioApi.Mappings;
using GimnasioApi.Models;
using GimnasioApi.Repositories;
using GimnasioApi.Security;

namespace GimnasioApi.Services;

public interface IMembresiaService
{
    // Catálogo
    Task<List<MembresiaDto>> GetAllAsync(bool? activas);
    Task<MembresiaDto> GetByIdAsync(int membresiaId);
    Task<MembresiaDto> CreateAsync(MembresiaCreateDto dto);
    Task<MembresiaDto> UpdateAsync(int membresiaId, MembresiaUpdateDto dto);
    Task DesactivarAsync(int membresiaId);

    // Membresías de socios
    Task<List<SocioMembresiaDto>> GetHistorialSocioAsync(int socioId);
    Task<SocioMembresiaDto> AsignarASocioAsync(int socioId, AsignarMembresiaDto dto);
    Task<SocioMembresiaDto> CambiarEstadoAsync(int socioId, int socioMembresiaId, CambiarEstadoMembresiaDto dto);
}

public class MembresiaService : IMembresiaService
{
    private readonly IMembresiaRepository _membresias;
    private readonly ISocioRepository _socios;

    public MembresiaService(IMembresiaRepository membresias, ISocioRepository socios)
    {
        _membresias = membresias;
        _socios = socios;
    }

    public async Task<List<MembresiaDto>> GetAllAsync(bool? activas) =>
        (await _membresias.GetAllFiltradoAsync(activas)).Select(m => m.ToDto()).ToList();

    public async Task<MembresiaDto> GetByIdAsync(int membresiaId) =>
        (await ObtenerAsync(membresiaId)).ToDto();

    public async Task<MembresiaDto> CreateAsync(MembresiaCreateDto dto)
    {
        var nombre = dto.Nombre.Trim();
        if (await _membresias.ExistsNombreAsync(nombre))
            throw new ConflictException($"Ya existe una membresía llamada '{nombre}'.");

        var membresia = new Membresia
        {
            Nombre = nombre,
            Descripcion = dto.Descripcion,
            DuracionDias = dto.DuracionDias,
            Precio = dto.Precio,
            EsRenovable = dto.EsRenovable,
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        await _membresias.AddAsync(membresia);
        await _membresias.SaveChangesAsync();
        return membresia.ToDto();
    }

    public async Task<MembresiaDto> UpdateAsync(int membresiaId, MembresiaUpdateDto dto)
    {
        var membresia = await ObtenerAsync(membresiaId);
        var nombre = dto.Nombre.Trim();

        if (await _membresias.ExistsNombreAsync(nombre, membresiaId))
            throw new ConflictException($"Ya existe otra membresía llamada '{nombre}'.");

        membresia.Nombre = nombre;
        membresia.Descripcion = dto.Descripcion;
        membresia.DuracionDias = dto.DuracionDias;
        membresia.Precio = dto.Precio;
        membresia.EsRenovable = dto.EsRenovable;
        membresia.IsActive = dto.IsActive;

        await _membresias.SaveChangesAsync();
        return membresia.ToDto();
    }

    /// <summary>Baja lógica: deja de ofrecerse, pero se conserva el historial de socios.</summary>
    public async Task DesactivarAsync(int membresiaId)
    {
        var membresia = await ObtenerAsync(membresiaId);
        membresia.IsActive = false;
        await _membresias.SaveChangesAsync();
    }

    public async Task<List<SocioMembresiaDto>> GetHistorialSocioAsync(int socioId)
    {
        _ = await _socios.GetByIdAsync(socioId)
            ?? throw new NotFoundException($"No existe el socio con id {socioId}.");
        return (await _membresias.GetHistorialSocioAsync(socioId)).Select(sm => sm.ToDto()).ToList();
    }

    public async Task<SocioMembresiaDto> AsignarASocioAsync(int socioId, AsignarMembresiaDto dto)
    {
        var socio = await _socios.GetByIdAsync(socioId)
                    ?? throw new NotFoundException($"No existe el socio con id {socioId}.");
        if (!socio.IsActive)
            throw new BusinessRuleException("No se puede asignar una membresía a un socio inactivo.");

        var membresia = await ObtenerAsync(dto.MembresiaId);
        if (!membresia.IsActive)
            throw new BusinessRuleException($"La membresía '{membresia.Nombre}' no está disponible (inactiva).");

        var inicio = dto.FechaInicio ?? DateOnly.FromDateTime(DateTime.Today);
        var fin = inicio.AddDays(membresia.DuracionDias);

        var solapada = await _membresias.GetActivaQueSolapaAsync(socioId, inicio);
        if (solapada != null)
            throw new ConflictException(
                $"El socio ya tiene una membresía ACTIVA hasta el {solapada.FechaFin:yyyy-MM-dd}. " +
                "Asigne la nueva con FechaInicio posterior o cambie el estado de la actual.");

        var socioMembresia = new SocioMembresium
        {
            SocioId = socioId,
            MembresiaId = membresia.MembresiaId,
            FechaInicio = inicio,
            FechaFin = fin,
            Estado = EstadosMembresia.Activa,
            MontoPagado = dto.MontoPagado ?? membresia.Precio,
            Notas = dto.Notas,
            CreatedAt = DateTime.Now
        };

        await _membresias.AddSocioMembresiaAsync(socioMembresia);
        await _membresias.SaveChangesAsync();

        socioMembresia.Membresia = membresia;
        return socioMembresia.ToDto();
    }

    public async Task<SocioMembresiaDto> CambiarEstadoAsync(int socioId, int socioMembresiaId, CambiarEstadoMembresiaDto dto)
    {
        var sm = await _membresias.GetSocioMembresiaAsync(socioMembresiaId);
        if (sm is null || sm.SocioId != socioId)
            throw new NotFoundException($"El socio {socioId} no tiene la membresía {socioMembresiaId}.");

        var nuevoEstado = dto.Estado.ToUpperInvariant();
        if (nuevoEstado == EstadosMembresia.Activa)
        {
            var otra = await _membresias.GetActivaQueSolapaAsync(socioId, sm.FechaInicio, socioMembresiaId);
            if (otra != null && otra.FechaInicio <= sm.FechaFin)
                throw new ConflictException("Ya existe otra membresía ACTIVA que se solapa con este periodo.");
        }

        sm.Estado = nuevoEstado;
        if (dto.Notas != null) sm.Notas = dto.Notas;
        await _membresias.SaveChangesAsync();
        return sm.ToDto();
    }

    private async Task<Membresia> ObtenerAsync(int membresiaId) =>
        await _membresias.GetByIdAsync(membresiaId)
        ?? throw new NotFoundException($"No existe la membresía con id {membresiaId}.");
}
