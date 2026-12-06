# SIGEPP – Backend (ASP.NET Core 10 + Firebase)

API REST del Sistema de Gestión de Prácticas Profesionales Universitarias (Programación Web CCC205, Q4 2026).
Autenticación con JWT y roles (`Admin`, `Empresa`, `Estudiante`), datos en Firebase Firestore.

## Requisitos
- .NET SDK 10.0
- Cuenta de Firebase con Firestore y Authentication (correo/contraseña) habilitados
- Archivo de cuenta de servicio de Firebase

## Configuración
1. Copiar el JSON de la cuenta de servicio a `PW Q4 2026 Backend 760/Config/firebase-credentials.json` (está en `.gitignore`, **no subirlo a git**).
2. Guardar los secretos con user-secrets (desde la carpeta del proyecto):
   ```bash
   dotnet user-secrets set "Jwt:Key" "una-clave-de-minimo-32-caracteres"
   dotnet user-secrets set "Firebase:ApiKey" "<Web API Key de Firebase>"
   dotnet user-secrets set "Seed:AdminEmail" "admin@correo.com"
   dotnet user-secrets set "Seed:AdminPassword" "<contraseña>"
   ```
   `Seed:*` crea el administrador inicial al arrancar. `Firebase:ProjectId` y CORS están en `appsettings.json`.
3. Ejecutar:
   ```bash
   dotnet run --project "PW Q4 2026 Backend 760"
   ```
   En desarrollo la documentación interactiva queda en `/scalar`.

## Pruebas manuales
Usar el archivo `PW Q4 2026 Backend 760.http` (VS Code con REST Client, o Visual Studio / Rider).
Hacer login, copiar el `token` a la variable `@token` y probar cada petición con el rol indicado en su título.

## Errores
Todos los errores de negocio responden `ProblemDetails` (`status`, `title`, `detail`):
400 datos inválidos, 401 sin sesión, 403 sin permiso, 404 no existe, 409 conflicto de estado.

---

## Módulo Bitácora y validación de horas

Archivos: `Controllers/LogbookController.cs`, `Services/LogbookService.cs`, `DTOs/LogbookDtos.cs`,
`Extensions/ModuleRegistration.Logbook.cs`. Usa las colecciones `LogEntries` e `Internships`.

### Endpoints
| Método | Ruta | Rol | Descripción |
|---|---|---|---|
| POST | `/api/internships/{internshipId}/logbook` | Estudiante | Registra fecha, horas y descripción (estado `Pendiente`) |
| GET | `/api/internships/{internshipId}/logbook?status=` | Estudiante*, Empresa*, Admin | Lista la bitácora |
| GET | `/api/internships/{internshipId}/logbook/progress` | Estudiante*, Empresa*, Admin | Horas registradas, validadas y pendientes vs. requeridas |
| PUT | `/api/logbook/{id}` | Estudiante | Corrige una entrada `Pendiente` o `Rechazada` |
| PUT | `/api/logbook/{id}/validate` | Empresa* | Valida las horas (comentario opcional) |
| PUT | `/api/logbook/{id}/reject` | Empresa* | Rechaza las horas (comentario obligatorio) |
| PUT | `/api/internships/{internshipId}/final-evaluation` | Empresa* | Registra evaluación y calificación (0–100) |

\* Solo sobre sus propios datos: el estudiante ve su práctica; la empresa, las de la empresa de la que es responsable.

### Reglas de negocio
- **Solo el responsable de la empresa** (`Company.OwnerUserId`) puede validar o rechazar horas y registrar la evaluación final.
- **Inmutabilidad:** una entrada `Validada` no se puede validar, rechazar ni editar de nuevo (409). La comprobación se hace dentro de una transacción de Firestore, así que una escritura concurrente tampoco puede alterarla.
- Una entrada `Rechazada` queda con el comentario de la empresa; si el estudiante la corrige vuelve a `Pendiente`.
- Fecha no futura; horas entre 0.25 y 24; máximo 24 h por día; no se pueden registrar más horas que las requeridas por la práctica (las rechazadas no cuentan).
- Solo se registran horas mientras la práctica está `EnCurso`.
- La evaluación final exige que las horas **validadas** alcancen las requeridas, solo se registra una vez y deja un registro en `StatusHistory` de la práctica.
- Cada revisión guarda `ReviewedBy`, `ReviewedAt` y `ReviewComment` (trazabilidad).

### Flujo de prueba (Escenarios 5 y 6)
1. Estudiante `POST .../logbook` → `Pendiente`.
2. Empresa `GET .../logbook?status=Pendiente` y `PUT .../validate` (o `/reject` con comentario).
3. Estudiante `GET .../logbook/progress` → ve el avance actualizado.
4. Al completar las horas validadas, la empresa hace `PUT .../final-evaluation`.
5. El cierre de la práctica y la constancia los hace la coordinación (módulo de prácticas).

> La práctica (`Internships`) la crea el módulo de aceptación de ofertas. Para probar la bitácora antes de que esté listo,
> crea un documento a mano en Firestore con: `StudentId`, `CompanyId`, `PositionId`, `ApplicationId`, `RequiredHours` (número),
> `Status = "EnCurso"`, `StartedAt`, `CreatedAt`, `UpdatedAt` y `StatusHistory = []`.

### Recomendación de seguridad (Firestore)
El backend usa credenciales de administrador, así que las reglas de Firestore no lo limitan. Para reforzar la inmutabilidad
también del lado de Firestore, configura reglas que denieguen escrituras de clientes sobre `LogEntries`
(todo pasa por la API).
