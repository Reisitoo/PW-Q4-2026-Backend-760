using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Extensions;

public static partial class ModuleRegistration
{
    // Implementa el gancho declarado en ModuleRegistration.cs para registrar el módulo de bitácora.
    static partial void AddLogbookModule(IServiceCollection services)
    {
        // Scoped: una instancia por petición HTTP.
        services.AddScoped<LogbookService>();
    }
}
