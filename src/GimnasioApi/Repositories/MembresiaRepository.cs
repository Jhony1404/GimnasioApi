using GimnasioApi.Data;
using GimnasioApi.Models;
using GimnasioApi.Security;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Repositories;

public interface IMembresiaRepository : IRepository<Membresia>
{
    Task<List<Membresia>> GetAllFiltradoAsync(bool? activas);
    Task<bool> ExistsNombreAsync(string nombre, int? excludeId = null);

    // Membresías por socio (tabla SocioMembresia)
    Task<List<SocioMembresium>> GetHistorialSocioAsync(int socioId);
    Task<SocioMembresium?> GetSocioMembresiaAsync(int socioMembresiaId);
    Task<SocioMembresium?> GetActivaQueSolapaAsync(int socioId, DateOnly desde, int? excludeId = null);
    Task<bool> TieneMembresiaVigenteAsync(int socioId, DateOnly fecha);
    Task AddSocioMembresiaAsync(SocioMembresium socioMembresia);
}

public class MembresiaRepository : Repository<Membresia>, IMembresiaRepository
{
    public MembresiaRepository(GimnasioDbContext context) : base(context) { }

    public async Task<List<Membresia>> GetAllFiltradoAsync(bool? activas)
    {
        IQueryable<Membresia> q = _dbSet.AsNoTracking();
        if (activas.HasValue)
            q = q.Where(m => m.IsActive == activas.Value);
        return await q.OrderBy(m => m.Precio).ThenBy(m => m.Nombre).ToListAsync();
    }

    public async Task<bool> ExistsNombreAsync(string nombre, int? excludeId = null) =>
        await _dbSet.AnyAsync(m => m.Nombre == nombre && (excludeId == null || m.MembresiaId != excludeId));

    public async Task<List<SocioMembresium>> GetHistorialSocioAsync(int socioId) =>
        await _context.SocioMembresia.AsNoTracking()
            .Include(sm => sm.Membresia)
            .Where(sm => sm.SocioId == socioId)
            .OrderByDescending(sm => sm.FechaInicio)
            .ThenByDescending(sm => sm.SocioMembresiaId)
            .ToListAsync();

    public async Task<SocioMembresium?> GetSocioMembresiaAsync(int socioMembresiaId) =>
        await _context.SocioMembresia
            .Include(sm => sm.Membresia)
            .FirstOrDefaultAsync(sm => sm.SocioMembresiaId == socioMembresiaId);

    public async Task<SocioMembresium?> GetActivaQueSolapaAsync(int socioId, DateOnly desde, int? excludeId = null) =>
        await _context.SocioMembresia
            .Where(sm => sm.SocioId == socioId
                         && sm.Estado == EstadosMembresia.Activa
                         && sm.FechaFin >= desde
                         && (excludeId == null || sm.SocioMembresiaId != excludeId))
            .OrderByDescending(sm => sm.FechaFin)
            .FirstOrDefaultAsync();

    public async Task<bool> TieneMembresiaVigenteAsync(int socioId, DateOnly fecha) =>
        await _context.SocioMembresia.AnyAsync(sm =>
            sm.SocioId == socioId
            && sm.Estado == EstadosMembresia.Activa
            && sm.FechaInicio <= fecha
            && sm.FechaFin >= fecha);

    public async Task AddSocioMembresiaAsync(SocioMembresium socioMembresia) =>
        await _context.SocioMembresia.AddAsync(socioMembresia);
}
