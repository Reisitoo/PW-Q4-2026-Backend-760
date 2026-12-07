using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Extensions;

public static partial class ModuleRegistration
{
    // Implementa el gancho declarado en ModuleRegistration.cs para registrar el módulo de prácticas.
    static partial void AddInternshipsModule(IServiceCollection services)
    {
        // Scoped: una instancia por petición HTTP. Usa StorageService y NotificationsService, que registra el módulo de postulaciones.
        services.AddScoped<InternshipsService>();
    }
}
