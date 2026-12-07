using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Extensions;

public static partial class ModuleRegistration
{
    // Implementa el gancho declarado en ModuleRegistration.cs para registrar este módulo.
    static partial void AddApplicationsModule(IServiceCollection services)
    {
        // Singleton: un solo cliente de Storage reutilizable (crearlo es costoso).
        services.AddSingleton<StorageService>();
        // Scoped: una instancia por petición HTTP.
        services.AddScoped<NotificationsService>();
        services.AddScoped<ApplicationsService>();
    }
}
