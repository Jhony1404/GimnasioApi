using GimnasioApi.DTOs;
using GimnasioApi.Exceptions;
using GimnasioApi.Mappings;
using GimnasioApi.Models;
using GimnasioApi.Repositories;
using GimnasioApi.Security;

namespace GimnasioApi.Services;

public interface IEntrenadorService
{
    Task<List<EntrenadorDto>> GetAllAsync(bool? activos);
    Task<EntrenadorDto> GetByIdAsync(int entrenadorId);
    Task<EntrenadorDto> CreateAsync(EntrenadorCreateDto dto);
    Task<EntrenadorDto> UpdateAsync(int entrenadorId, EntrenadorUpdateDto dto);
    Task DesactivarAsync(int entrenadorId);
    Task<AsignacionDto> AsignarSocioAsync(int entrenadorId, int socioId);
    Task DesasignarSocioAsync(int entrenadorId, int socioId);
    Task<List<SocioDto>> GetSociosAsignadosAsync(int entrenadorId);
    Task<List<SocioDto>> GetMisSociosAsync(int userId);
    Task<SocioDto> GetMiSocioAsync(int userId, int socioId);
}

public class EntrenadorService : IEntrenadorService
{
    private readonly IEntrenadorRepository _entrenadores;
    private readonly ISocioRepository _socios;
    private readonly IAuthService _auth;
    private readonly IAccesoService _acceso;

    public EntrenadorService(IEntrenadorRepository entrenadores, ISocioRepository socios,
        IAuthService auth, IAccesoService acceso)
    {
        _entrenadores = entrenadores;
        _socios = socios;
        _auth = auth;
        _acceso = acceso;
    }

    public async Task<List<EntrenadorDto>> GetAllAsync(bool? activos) =>
        (await _entrenadores.GetAllDetalleAsync(activos)).Select(e => e.ToDto()).ToList();

    public async Task<EntrenadorDto> GetByIdAsync(int entrenadorId) =>
        (await ObtenerAsync(entrenadorId)).ToDto();

    public async Task<EntrenadorDto> CreateAsync(EntrenadorCreateDto dto)
    {
        var user = await _auth.PrepararNuevoUsuarioAsync(dto.UserName, dto.Email, dto.Password, dto.PhoneNumber, Roles.Entrenador);

        var entrenador = new Entrenadore
        {
            User = user,
            Especialidad = dto.Especialidad,
            Certificaciones = dto.Certificaciones,
            FechaIngreso = dto.FechaIngreso ?? DateOnly.FromDateTime(DateTime.Today),
            IsActive = true
        };

        await _entrenadores.AddAsync(entrenador);
        await _entrenadores.SaveChangesAsync();

        return (await ObtenerAsync(entrenador.EntrenadorId)).ToDto();
    }

    public async Task<EntrenadorDto> UpdateAsync(int entrenadorId, EntrenadorUpdateDto dto)
    {
        var entrenador = await ObtenerAsync(entrenadorId);

        if (!string.IsNullOrWhiteSpace(dto.Email))
            await _auth.CambiarEmailAsync(entrenador.User, dto.Email);
        if (dto.PhoneNumber != null) entrenador.User.PhoneNumber = dto.PhoneNumber;
        if (dto.Especialidad != null) entrenador.Especialidad = dto.Especialidad;
        if (dto.Certificaciones != null) entrenador.Certificaciones = dto.Certificaciones;
        if (dto.IsActive.HasValue)
        {
            entrenador.IsActive = dto.IsActive.Value;
            entrenador.User.IsActive = dto.IsActive.Value;
        }

        entrenador.User.UpdatedAt = DateTime.Now;
        await _entrenadores.SaveChangesAsync();
        return entrenador.ToDto();
    }

    public async Task DesactivarAsync(int entrenadorId)
    {
        var entrenador = await ObtenerAsync(entrenadorId);
        entrenador.IsActive = false;
        entrenador.User.IsActive = false;
        entrenador.User.UpdatedAt = DateTime.Now;
        await _entrenadores.SaveChangesAsync();
    }

    public async Task<AsignacionDto> AsignarSocioAsync(int entrenadorId, int socioId)
    {
        var entrenador = await ObtenerAsync(entrenadorId);
        if (!entrenador.IsActive)
            throw new BusinessRuleException("No se puede asignar socios a un entrenador inactivo.");

        var socio = await _socios.GetByIdAsync(socioId)
                    ?? throw new NotFoundException($"No existe el socio con id {socioId}.");
        if (!socio.IsActive)
            throw new BusinessRuleException("No se puede asignar un socio inactivo.");

        var asignacion = await _entrenadores.GetAsignacionAsync(socioId, entrenadorId);
        if (asignacion is { Activo: true })
            throw new ConflictException($"El socio {socioId} ya está asignado al entrenador {entrenadorId}.");

        if (asignacion is null)
        {
            asignacion = new SocioEntrenador
            {
                SocioId = socioId,
                EntrenadorId = entrenadorId,
                FechaAsignacion = DateOnly.FromDateTime(DateTime.Today),
                Activo = true
            };
            await _entrenadores.AddAsignacionAsync(asignacion);
        }
        else
        {
            // Reactivar una asignación anterior.
            asignacion.Activo = true;
            asignacion.FechaAsignacion = DateOnly.FromDateTime(DateTime.Today);
        }

        await _entrenadores.SaveChangesAsync();
        return asignacion.ToDto();
    }

    public async Task DesasignarSocioAsync(int entrenadorId, int socioId)
    {
        var asignacion = await _entrenadores.GetAsignacionAsync(socioId, entrenadorId);
        if (asignacion is null || !asignacion.Activo)
            throw new NotFoundException($"El socio {socioId} no está asignado al entrenador {entrenadorId}.");

        asignacion.Activo = false;
        await _entrenadores.SaveChangesAsync();
    }

    public async Task<List<SocioDto>> GetSociosAsignadosAsync(int entrenadorId)
    {
        await ObtenerAsync(entrenadorId);
        return (await _socios.GetByEntrenadorAsync(entrenadorId)).Select(s => s.ToDto()).ToList();
    }

    public async Task<List<SocioDto>> GetMisSociosAsync(int userId)
    {
        var entrenador = await _acceso.GetEntrenadorActualAsync(userId);
        return (await _socios.GetByEntrenadorAsync(entrenador.EntrenadorId)).Select(s => s.ToDto()).ToList();
    }

    public async Task<SocioDto> GetMiSocioAsync(int userId, int socioId)
    {
        await _acceso.VerificarAccesoASocioAsync(socioId, userId, esAdmin: false);
        var socio = await _socios.GetDetalleByIdAsync(socioId)
                    ?? throw new NotFoundException($"No existe el socio con id {socioId}.");
        return socio.ToDto();
    }

    private async Task<Entrenadore> ObtenerAsync(int entrenadorId) =>
        await _entrenadores.GetDetalleByIdAsync(entrenadorId)
        ?? throw new NotFoundException($"No existe el entrenador con id {entrenadorId}.");
}
