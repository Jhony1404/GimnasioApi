using GimnasioApi.DTOs;
using GimnasioApi.Exceptions;
using GimnasioApi.Models;
using GimnasioApi.Repositories;

namespace GimnasioApi.Services;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request);
    Task<UsuarioActualDto> GetUsuarioActualAsync(int userId);
    Task CambiarPasswordAsync(int userId, CambiarPasswordRequest request);

    /// <summary>Valida unicidad y arma un nuevo User con hash BCrypt y el rol indicado (sin guardar).</summary>
    Task<User> PrepararNuevoUsuarioAsync(string userName, string email, string password, string? phone, string rol);

    /// <summary>Valida que el email no lo use otro usuario y lo asigna normalizado.</summary>
    Task CambiarEmailAsync(User user, string nuevoEmail);
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly ITokenService _tokens;

    public AuthService(IUserRepository users, ITokenService tokens)
    {
        _users = users;
        _tokens = tokens;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var user = await _users.GetByUserNameOrEmailAsync(request.UsuarioOEmail);

        // Mismo mensaje para usuario inexistente o contraseña errónea (no revelar cuál falló).
        if (user is null || !VerificarPassword(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Usuario o contraseña incorrectos.");

        if (!user.IsActive)
            throw new ForbiddenException("La cuenta está desactivada. Comuníquese con administración.");

        var roles = RolesActivos(user);
        if (roles.Count == 0)
            throw new ForbiddenException("El usuario no tiene roles asignados.");

        user.LastLoginAt = DateTime.Now;
        await _users.SaveChangesAsync();

        var (token, expira) = _tokens.GenerarToken(user, roles);

        return new LoginResponse
        {
            Token = token,
            ExpiraEnUtc = expira,
            UserId = user.UserId,
            UserName = user.UserName,
            Email = user.Email,
            Roles = roles,
            SocioId = user.Socio?.SocioId,
            EntrenadorId = user.Entrenadore?.EntrenadorId
        };
    }

    public async Task<UsuarioActualDto> GetUsuarioActualAsync(int userId)
    {
        var user = await _users.GetWithRolesAsync(userId)
                   ?? throw new NotFoundException("Usuario no encontrado.");

        return new UsuarioActualDto
        {
            UserId = user.UserId,
            UserName = user.UserName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Roles = RolesActivos(user),
            SocioId = user.Socio?.SocioId,
            EntrenadorId = user.Entrenadore?.EntrenadorId,
            LastLoginAt = user.LastLoginAt
        };
    }

    public async Task CambiarPasswordAsync(int userId, CambiarPasswordRequest request)
    {
        var user = await _users.GetByIdAsync(userId)
                   ?? throw new NotFoundException("Usuario no encontrado.");

        if (!VerificarPassword(request.PasswordActual, user.PasswordHash))
            throw new BusinessRuleException("La contraseña actual no es correcta.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.PasswordNueva);
        user.UpdatedAt = DateTime.Now;
        await _users.SaveChangesAsync();
    }

    public async Task<User> PrepararNuevoUsuarioAsync(string userName, string email, string password, string? phone, string rol)
    {
        var normUser = userName.Trim().ToUpperInvariant();
        var normEmail = email.Trim().ToUpperInvariant();

        if (await _users.ExistsUserNameAsync(normUser))
            throw new ConflictException($"El nombre de usuario '{userName}' ya está registrado.");
        if (await _users.ExistsEmailAsync(normEmail))
            throw new ConflictException($"El email '{email}' ya está registrado.");

        var role = await _users.GetRoleByNameAsync(rol)
                   ?? throw new BusinessRuleException($"El rol {rol} no existe o está inactivo.");

        var ahora = DateTime.Now;
        var user = new User
        {
            UserName = userName.Trim(),
            NormalizedUserName = normUser,
            Email = email.Trim(),
            NormalizedEmail = normEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            PhoneNumber = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
            IsActive = true,
            CreatedAt = ahora
        };
        user.UserRoles.Add(new UserRole { RoleId = role.RoleId, AssignedAt = ahora });
        return user;
    }

    public async Task CambiarEmailAsync(User user, string nuevoEmail)
    {
        var norm = nuevoEmail.Trim().ToUpperInvariant();
        if (norm == user.NormalizedEmail) return;

        if (await _users.ExistsEmailAsync(norm, user.UserId))
            throw new ConflictException($"El email '{nuevoEmail}' ya está registrado por otro usuario.");

        user.Email = nuevoEmail.Trim();
        user.NormalizedEmail = norm;
    }

    private static List<string> RolesActivos(User user) =>
        user.UserRoles
            .Where(ur => ur.Role != null && ur.Role.IsActive)
            .Select(ur => ur.Role.Name)
            .ToList();

    private static bool VerificarPassword(string password, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch (Exception)
        {
            // Hash con formato inválido (p. ej. el texto "**HASH**" del script original).
            return false;
        }
    }
}
