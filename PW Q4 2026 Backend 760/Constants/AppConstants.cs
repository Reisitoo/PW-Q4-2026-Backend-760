namespace PW_Q4_2026_Backend_760.Constants;

/// <summary>Roles del sistema. Se guardan como texto en Firestore y en el claim de rol del JWT.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Empresa = "Empresa";
    public const string Estudiante = "Estudiante";
}

/// <summary>Nombres de las colecciones de Firestore.</summary>
public static class Collections
{
    public const string Users = "Users";
    public const string Companies = "Companies";
    public const string Plazas = "Plazas";
    public const string Applications = "Applications";
    public const string Internships = "Internships";
    public const string LogEntries = "LogEntries";
    public const string Notifications = "Notifications";
}

public static class AppClaims
{
    public const string CompanyId = "companyId";
}

public static class CompanyStatus
{
    public const string Pendiente = "Pendiente";
    public const string Aprobada = "Aprobada";
    public const string Rechazada = "Rechazada";
}

public static class PlazasStatus
{
    public const string EnRevision = "EnRevision";
    public const string Publicada = "Publicada";
    public const string Suspendida = "Suspendida";
    public const string Cerrada = "Cerrada";
}

public static class PositionModality
{
    public const string Presencial = "Presencial";
    public const string Remota = "Remota";
    public const string Hibrida = "Hibrida";
}

public static class ApplicationStatus
{
    public const string Enviada = "Enviada";
    public const string Preseleccionada = "Preseleccionada";
    public const string Entrevista = "Entrevista";
    public const string Seleccionada = "Seleccionada";   // con oferta enviada
    public const string Rechazada = "Rechazada";
    public const string Aceptada = "Aceptada";           // el estudiante aceptó la oferta
    public const string Declinada = "Declinada";         // el estudiante rechazó la oferta
    public const string Cancelada = "Cancelada";         // cancelada automáticamente al aceptar otra oferta

    /// <summary>Estados que cuentan como "postulación activa" (límite de 5 por estudiante).</summary>
    public static readonly string[] Active = [Enviada, Preseleccionada, Entrevista, Seleccionada];
}

public static class InternshipStatus
{
    public const string EnCurso = "EnCurso";
    public const string Finalizada = "Finalizada";
}

public static class LogEntryStatus
{
    public const string Pendiente = "Pendiente";
    public const string Validada = "Validada";     // inmutable
    public const string Rechazada = "Rechazada";
}
