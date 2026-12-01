using GimnasioApi.Data;
using GimnasioApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Repositories;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByUserNameOrEmailAsync(string userNameOrEmail);
    Task<User?> GetWithRolesAsync(int userId);
    Task<bool> ExistsUserNameAsync(string normalizedUserName);
    Task<bool> ExistsEmailAsync(string normalizedEmail, int? excludeUserId = null);
    Task<Role?> GetRoleByNameAsync(string roleName);
}

public class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(GimnasioDbContext context) : base(context) { }

    private IQueryable<User> WithRoles() => _dbSet
        .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
        .Include(u => u.Socio)
        .Include(u => u.Entrenadore);

    public async Task<User?> GetByUserNameOrEmailAsync(string userNameOrEmail)
    {
        var normalized = userNameOrEmail.Trim().ToUpperInvariant();
        return await WithRoles()
            .FirstOrDefaultAsync(u => u.NormalizedUserName == normalized || u.NormalizedEmail == normalized);
    }

    public async Task<User?> GetWithRolesAsync(int userId) =>
        await WithRoles().FirstOrDefaultAsync(u => u.UserId == userId);

    public async Task<bool> ExistsUserNameAsync(string normalizedUserName) =>
        await _dbSet.AnyAsync(u => u.NormalizedUserName == normalizedUserName);

    public async Task<bool> ExistsEmailAsync(string normalizedEmail, int? excludeUserId = null) =>
        await _dbSet.AnyAsync(u => u.NormalizedEmail == normalizedEmail
                                   && (excludeUserId == null || u.UserId != excludeUserId));

    public async Task<Role?> GetRoleByNameAsync(string roleName)
    {
        var normalized = roleName.ToUpperInvariant();
        return await _context.Roles.FirstOrDefaultAsync(r => r.NormalizedName == normalized && r.IsActive);
    }
}
