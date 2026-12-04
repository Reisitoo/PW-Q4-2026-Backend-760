using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.Models;
using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Infrastructure;

/// <summary>
/// Crea (si no existe) la cuenta del administrador inicial a partir de Seed:AdminEmail / Seed:AdminPassword.
/// Sin esto nadie puede aprobar empresas ni habilitar estudiantes.
/// </summary>
public static class AdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("AdminSeeder");

        var email = configuration["Seed:AdminEmail"]?.Trim().ToLowerInvariant();
        var password = configuration["Seed:AdminPassword"];
        var name = configuration["Seed:AdminName"] ?? "Coordinación de Prácticas";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("Seed de administrador omitido: Seed:AdminEmail / Seed:AdminPassword no configurados.");
            return;
        }

        try
        {
            using var scope = services.CreateScope();
            var firebaseAuth = scope.ServiceProvider.GetRequiredService<FirebaseAuthService>();
            var users = scope.ServiceProvider.GetRequiredService<UserService>();

            string uid;
            try
            {
                uid = await firebaseAuth.SignUpAsync(email, password);
            }
            catch (AppException ex) when (ex.StatusCode == StatusCodes.Status409Conflict)
            {
                uid = await firebaseAuth.SignInAsync(email, password);
            }

            var existing = await users.GetByIdAsync(uid);
            if (existing is null)
            {
                await users.SaveAsync(new User
                {
                    Id = uid,
                    FullName = name,
                    Email = email,
                    Role = Roles.Admin
                });
                logger.LogInformation("Administrador inicial creado: {Email}", email);
            }
            else if (existing.Role != Roles.Admin)
            {
                existing.Role = Roles.Admin;
                await users.SaveAsync(existing);
                logger.LogInformation("Usuario {Email} promovido a administrador.", email);
            }
        }
        catch (Exception ex)
        {
            // Nunca tumbar el arranque de la API por el seed.
            logger.LogError(ex, "No se pudo crear el administrador inicial.");
        }
    }
}
