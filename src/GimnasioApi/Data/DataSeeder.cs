using GimnasioApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Data;

/// <summary>
/// Completa los datos de ejemplo del script SQL para que se puedan usar desde la API:
/// 1) El script inserta los usuarios demo con PasswordHash = '**HASH**' (texto simulado).
///    Aquí se reemplaza por un hash BCrypt real de "Seed:DefaultPassword".
/// 2) Asigna el socio demo al entrenador demo (el script no llena SocioEntrenador).
/// Es idempotente: si ya se aplicó, no hace nada.
/// </summary>
public static class DataSeeder
{
    private const string HashSimulado = "**HASH**";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GimnasioDbContext>();

        try
        {
            if (!await db.Database.CanConnectAsync())
            {
                logger.LogError("No se pudo conectar a la base de datos. Revise ConnectionStrings:GimnasioDb y que se haya ejecutado database/script-bdgym.sql.");
                return;
            }

            var defaultPassword = config["Seed:DefaultPassword"];
            if (string.IsNullOrWhiteSpace(defaultPassword))
                defaultPassword = "Gym12345*";

            var pendientes = await db.Users.Where(u => u.PasswordHash == HashSimulado).ToListAsync();
            foreach (var u in pendientes)
            {
                u.PasswordHash = BCrypt.Net.BCrypt.HashPassword(defaultPassword);
                u.UpdatedAt = DateTime.Now;
            }

            var socioDemo = await db.Socios.FirstOrDefaultAsync(s => s.User.UserName == "socio");
            var entrenadorDemo = await db.Entrenadores.FirstOrDefaultAsync(e => e.User.UserName == "entrenador");
            var asignado = false;

            if (socioDemo != null && entrenadorDemo != null &&
                !await db.SocioEntrenadors.AnyAsync(se => se.SocioId == socioDemo.SocioId && se.EntrenadorId == entrenadorDemo.EntrenadorId))
            {
                db.SocioEntrenadors.Add(new SocioEntrenador
                {
                    SocioId = socioDemo.SocioId,
                    EntrenadorId = entrenadorDemo.EntrenadorId,
                    FechaAsignacion = DateOnly.FromDateTime(DateTime.Today),
                    Activo = true
                });
                asignado = true;
            }

            await db.SaveChangesAsync();

            if (pendientes.Count > 0)
                logger.LogInformation("Seed: {Count} usuario(s) demo con contraseña inicial configurada.", pendientes.Count);
            if (asignado)
                logger.LogInformation("Seed: socio demo asignado al entrenador demo.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al ejecutar el seed inicial.");
        }
    }
}
