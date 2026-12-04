namespace PW_Q4_2026_Backend_760.Extensions;

/// <summary>
/// Punto de registro de servicios por módulo, para que nadie edite Program.cs y se generen conflictos.
/// Cada integrante crea SU propio archivo (ej. Extensions/ModuleRegistration.Companies.cs) con:
///
///   namespace PW_Q4_2026_Backend_760.Extensions;
///   public static partial class ModuleRegistration
///   {
///       static partial void AddCompaniesModule(IServiceCollection services)
///       {
///           services.AddScoped&lt;CompanyService&gt;();
///       }
///   }
///
/// Si el archivo no existe, la llamada simplemente se ignora.
/// </summary>
public static partial class ModuleRegistration
{
    public static IServiceCollection AddModules(this IServiceCollection services)
    {
        AddCompaniesModule(services);      // Yahir: empresas y plazas
        AddApplicationsModule(services);   // Fernando: postulaciones
        AddInternshipsModule(services);    // Nohely: aceptar oferta y prácticas
        AddLogbookModule(services);        // Kener: bitácora
        AddReportsModule(services);        // Yahir: reportes
        return services;
    }

    static partial void AddCompaniesModule(IServiceCollection services);
    static partial void AddApplicationsModule(IServiceCollection services);
    static partial void AddInternshipsModule(IServiceCollection services);
    static partial void AddLogbookModule(IServiceCollection services);
    static partial void AddReportsModule(IServiceCollection services);
}
