using GimnasioApi.Data;
using GimnasioApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Repositories;

public interface IEntrenadorRepository : IRepository<Entrenadore>
{
    Task<List<Entrenadore>> GetAllDetalleAsync(bool? activos);
    Task<Entrenadore?> GetDetalleByIdAsync(int entrenadorId);
    Task<Entrenadore?> GetByUserIdAsync(int userId);
    Task<SocioEntrenador?> GetAsignacionAsync(int socioId, int entrenadorId);
    Task AddAsignacionAsync(SocioEntrenador asignacion);
}

public class EntrenadorRepository : Repository<Entrenadore>, IEntrenadorRepository
{
    public EntrenadorRepository(GimnasioDbContext context) : base(context) { }

    private IQueryable<Entrenadore> Detalle() => _dbSet
        .Include(e => e.User)
        .Include(e => e.SocioEntrenadors);

    public async Task<List<Entrenadore>> GetAllDetalleAsync(bool? activos)
    {
        IQueryable<Entrenadore> q = Detalle().AsNoTracking();
        if (activos.HasValue)
            q = q.Where(e => e.IsActive == activos.Value);
        return await q.OrderBy(e => e.EntrenadorId).ToListAsync();
    }

    public async Task<Entrenadore?> GetDetalleByIdAsync(int entrenadorId) =>
        await Detalle().FirstOrDefaultAsync(e => e.EntrenadorId == entrenadorId);

    public async Task<Entrenadore?> GetByUserIdAsync(int userId) =>
        await Detalle().FirstOrDefaultAsync(e => e.UserId == userId);

    public async Task<SocioEntrenador?> GetAsignacionAsync(int socioId, int entrenadorId) =>
        await _context.SocioEntrenadors.FirstOrDefaultAsync(se => se.SocioId == socioId && se.EntrenadorId == entrenadorId);

    public async Task AddAsignacionAsync(SocioEntrenador asignacion) =>
        await _context.SocioEntrenadors.AddAsync(asignacion);
}
