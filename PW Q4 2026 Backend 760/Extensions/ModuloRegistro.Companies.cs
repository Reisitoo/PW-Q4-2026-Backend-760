using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Extensions;

public static partial class ModuleRegistration
{
    static partial void AddCompaniesModule(IServiceCollection services)
    {
        services.AddScoped<CompaniesService>();
        services.AddScoped<RequerimientosCarreraService>();
        services.AddScoped<PlazasService>();
    }
}
