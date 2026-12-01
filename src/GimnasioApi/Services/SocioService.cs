using GimnasioApi.DTOs;
using GimnasioApi.Exceptions;
using GimnasioApi.Mappings;
using GimnasioApi.Models;
using GimnasioApi.Repositories;
using GimnasioApi.Security;

namespace GimnasioApi.Services;

public interface ISocioService
{
    Task<List<SocioDto>> GetAllAsync(bool? activos, string? buscar);
    Task<SocioDto> GetByIdAsync(int socioId);
    Task<SocioDto> CreateAsync(SocioCreateDto dto);
    Task<SocioDto> UpdateAsync(int socioId, SocioUpdateDto dto);
    Task DesactivarAsync(int socioId);
    Task<SocioDto> GetPerfilAsync(int userId);
}

public class SocioService : ISocioService
{
    private readonly ISocioRepository _socios;
    private readonly IAuthService _auth;
    private readonly IAccesoService _acceso;

    public SocioService(ISocioRepository socios, IAuthService auth, IAccesoService acceso)
    {
        _socios = socios;
        _auth = auth;
        _acceso = acceso;
    }

    public async Task<List<SocioDto>> GetAllAsync(bool? activos, string? buscar) =>
        (await _socios.GetAllDetalleAsync(activos, buscar)).Select(s => s.ToDto()).ToList();

    public async Task<SocioDto> GetByIdAsync(int socioId) =>
        (await ObtenerAsync(socioId)).ToDto();

    public async Task<SocioDto> CreateAsync(SocioCreateDto dto)
    {
        ValidarFechaNacimiento(dto.FechaNacimiento);

        var user = await _auth.PrepararNuevoUsuarioAsync(dto.UserName, dto.Email, dto.Password, dto.PhoneNumber, Roles.Socio);

        var socio = new Socio
        {
            User = user,
            FechaNacimiento = dto.FechaNacimiento,
            Genero = dto.Genero?.ToUpperInvariant(),
            AlturaCm = dto.AlturaCm,
            PesoKg = dto.PesoKg,
            EmergenciaNombre = dto.EmergenciaNombre,
            EmergenciaTelefono = dto.EmergenciaTelefono,
            FechaRegistro = DateOnly.FromDateTime(DateTime.Today),
            IsActive = true
        };

        // Users + UserRoles + Socios se insertan en un único SaveChanges (una transacción).
        await _socios.AddAsync(socio);
        await _socios.SaveChangesAsync();

        return (await ObtenerAsync(socio.SocioId)).ToDto();
    }

    public async Task<SocioDto> UpdateAsync(int socioId, SocioUpdateDto dto)
    {
        var socio = await ObtenerAsync(socioId);
        ValidarFechaNacimiento(dto.FechaNacimiento);

        if (!string.IsNullOrWhiteSpace(dto.Email))
            await _auth.CambiarEmailAsync(socio.User, dto.Email);
        if (dto.PhoneNumber != null) socio.User.PhoneNumber = dto.PhoneNumber;
        if (dto.FechaNacimiento.HasValue) socio.FechaNacimiento = dto.FechaNacimiento;
        if (dto.Genero != null) socio.Genero = dto.Genero.ToUpperInvariant();
        if (dto.AlturaCm.HasValue) socio.AlturaCm = dto.AlturaCm;
        if (dto.PesoKg.HasValue) socio.PesoKg = dto.PesoKg;
        if (dto.EmergenciaNombre != null) socio.EmergenciaNombre = dto.EmergenciaNombre;
        if (dto.EmergenciaTelefono != null) socio.EmergenciaTelefono = dto.EmergenciaTelefono;
        if (dto.IsActive.HasValue)
        {
            socio.IsActive = dto.IsActive.Value;
            socio.User.IsActive = dto.IsActive.Value;
        }

        socio.User.UpdatedAt = DateTime.Now;
        await _socios.SaveChangesAsync();
        return socio.ToDto();
    }

    /// <summary>Baja lógica: se conserva el historial (asistencias, membresías, rutinas).</summary>
    public async Task DesactivarAsync(int socioId)
    {
        var socio = await ObtenerAsync(socioId);
        socio.IsActive = false;
        socio.User.IsActive = false;
        socio.User.UpdatedAt = DateTime.Now;
        await _socios.SaveChangesAsync();
    }

    public async Task<SocioDto> GetPerfilAsync(int userId) =>
        (await _acceso.GetSocioActualAsync(userId)).ToDto();

    private async Task<Socio> ObtenerAsync(int socioId) =>
        await _socios.GetDetalleByIdAsync(socioId)
        ?? throw new NotFoundException($"No existe el socio con id {socioId}.");

    private static void ValidarFechaNacimiento(DateOnly? fecha)
    {
        if (fecha.HasValue && fecha.Value > DateOnly.FromDateTime(DateTime.Today))
            throw new BusinessRuleException("La fecha de nacimiento no puede ser futura.");
    }
}
