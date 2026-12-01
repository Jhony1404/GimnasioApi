using GimnasioApi.Data;
using GimnasioApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Repositories;

public interface ISocioRepository : IRepository<Socio>
{
    Task<List<Socio>> GetAllDetalleAsync(bool? activos, string? buscar);
    Task<Socio?> GetDetalleByIdAsync(int socioId);
    Task<Socio?> GetDetalleByUserIdAsync(int userId);
    Task<List<Socio>> GetByEntrenadorAsync(int entrenadorId);
    Task<bool> EstaAsignadoAsync(int socioId, int entrenadorId);
}

public class SocioRepository : Repository<Socio>, ISocioRepository
{
    public SocioRepository(GimnasioDbContext context) : base(context) { }

    private IQueryable<Socio> Detalle() => _dbSet
        .Include(s => s.User)
        .Include(s => s.SocioMembresia).ThenInclude(sm => sm.Membresia);

    public async Task<List<Socio>> GetAllDetalleAsync(bool? activos, string? buscar)
    {
        IQueryable<Socio> q = Detalle().AsNoTracking();

        if (activos.HasValue)
            q = q.Where(s => s.IsActive == activos.Value);

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var b = buscar.Trim().ToUpperInvariant();
            q = q.Where(s => s.User.NormalizedUserName.Contains(b) || s.User.NormalizedEmail.Contains(b));
        }

        return await q.OrderBy(s => s.SocioId).ToListAsync();
    }

    public async Task<Socio?> GetDetalleByIdAsync(int socioId) =>
        await Detalle().FirstOrDefaultAsync(s => s.SocioId == socioId);

    public async Task<Socio?> GetDetalleByUserIdAsync(int userId) =>
        await Detalle().FirstOrDefaultAsync(s => s.UserId == userId);

    public async Task<List<Socio>> GetByEntrenadorAsync(int entrenadorId) =>
        await Detalle().AsNoTracking()
            .Where(s => s.SocioEntrenadors.Any(se => se.EntrenadorId == entrenadorId && se.Activo))
            .OrderBy(s => s.SocioId)
            .ToListAsync();

    public async Task<bool> EstaAsignadoAsync(int socioId, int entrenadorId) =>
        await _context.SocioEntrenadors.AnyAsync(se =>
            se.SocioId == socioId && se.EntrenadorId == entrenadorId && se.Activo);
}
