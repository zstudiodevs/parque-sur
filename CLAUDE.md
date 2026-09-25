# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Estado del proyecto

- `backend/` — API ASP.NET Core (.NET 10), monolito modular. Hoy solo existe el módulo Users con alta de usuarios.
- `frontend/` — carpeta vacía; está previsto un proyecto Angular (el `.gitignore` ya contempla `.angular/`, `node_modules/`, `dist/`). Cuando se cree, documentar aquí sus comandos (`ng serve`, `ng test`, etc.).
- No hay tests, README ni reglas de Cursor/Copilot.

## Comandos backend (desde `backend/`)

```bash
dotnet build backend.slnx
```

```bash
dotnet run --project ParqueSur.API
```

La API escucha en `http://localhost:5188` (perfil `http`) o `https://localhost:7272` (perfil `https`). En Development se expone el documento OpenAPI en `/openapi/v1.json`. `ParqueSur.API/ParqueSur.API.http` contiene peticiones de ejemplo.

Migraciones EF Core del módulo Users:

```bash
dotnet ef migrations add <Nombre> --project Modules/Users/ParqueSur.Users.Persistence --startup-project ParqueSur.API --context UsersDbContext --output-dir Migrations
```

```bash
dotnet ef database update --project Modules/Users/ParqueSur.Users.Persistence --startup-project ParqueSur.API --context UsersDbContext
```

Nota: `dotnet` no está en el PATH de las shells de Claude en esta máquina; usar la ruta completa `"/c/Program Files/dotnet/dotnet.exe"` (Bash) o `& "C:\Program Files\dotnet\dotnet.exe"` (PowerShell).

### Configuración

- Connection string `ConnectionStrings:DefaultConnection` (SQL Server). El valor real está en **user-secrets** del proyecto `ParqueSur.API`; en los `appsettings*.json` está vacío. Los user-secrets solo se cargan en `Development` (que es el entorno por defecto de `dotnet ef`).
- Cada módulo usa su propio schema (`Users`) y su propia tabla `__EFMigrationsHistory` dentro de ese schema, compartiendo la misma base de datos.

## Arquitectura backend

`ParqueSur.API` es el host único; cada módulo vive en `backend/Modules/<Módulo>/` dividido en capas:

- **Domain** — entidades, constantes de validación y excepciones de dominio. Tipos `internal`, visibles para Persistence vía `InternalsVisibleTo`. Referencia a Shared.
- **Persistence** — `UsersDbContext` (`IdentityDbContext<User, IdentityRole<Guid>, Guid>`), configuraciones `IEntityTypeConfiguration`, migraciones y el repositorio. Referencia a Domain y Contracts.
- **Application** — servicios que orquestan casos de uso. Referencia a Persistence, Contracts y Shared.
- **Contracts** — tipos públicos: DTOs (`CreateUserRequest`, `UserDto`) e interfaces (`IUsersService`, `IUsersRepository`).
- **Shared** (`Modules/Shared/ParqueSur.Shared`) — `DomainException` y `PersistenceException` (bases abstractas) y `OperationResult<T>`.

Registro de dependencias encadenado: cada capa expone `Add<Módulo><Capa>(IServiceCollection, IConfiguration)` en su `DependencyInjection.cs`. La API solo llama a `AddUsersApplication(...)`, que llama a `AddUsersPersistence(...)` (DbContext, `AddIdentityCore<User>` + roles + EF stores, repositorio).

### Flujo de una petición (Users)

`UsersController` → `IUsersService` (Application) → `IUsersRepository` (Persistence) → `UserManager<User>`.

- **El repositorio es el único que usa `UserManager`** (alta, modificación, lectura y borrado lógico). Las escrituras siempre pasan por `UserManager` (`CreateAsync`, `UpdateAsync`), nunca por `dbContext.Users.Add/Update`, para que Identity hashee la contraseña, normalice email/username y aplique sus validaciones. El borrado es lógico (`user.Delete()` + `UpdateAsync`).
- El repositorio recibe/devuelve DTOs de Contracts; `User` nunca sale de Persistence.
- Errores: el dominio **lanza** excepciones (`DomainException`); los fallos de Identity se convierten en excepciones que heredan de `PersistenceException` (p. ej. `UserCreationFailedException` con la lista `Errors`). El servicio las captura y devuelve `OperationResult<T>`; el controlador traduce `IsSuccess`/`ErrorMessage` a HTTP.
- Logging con `[LoggerMessage]` en una clase `Extensions/LoggingExtensions.cs` por proyecto.

### Convenciones del dominio (ver módulo Users)

- Entidades con constructor privado, factoría estática `Create(...)` que recibe todos los datos obligatorios y métodos `SetX(...)` que validan e **lanzan** excepciones de dominio. Cada setter actualiza `UpdatedAt`.
- Una clase de excepción por regla violada (`FirstNameMinLengthException`, …), con constructor primario, heredando de `DomainException`, con mensaje en inglés y propiedad `Value` con el valor recibido.
- Límites de longitud centralizados en `Constants/<Entidad>Constants.cs`; la configuración de EF los reutiliza para `HasMaxLength`.
- `User` hereda de `IdentityUser<Guid>`; `SetEmail` también asigna `UserName`. Soft delete vía `DeletedAt` + `UserStatus` (enum en `Enums/`, persistido como string).
- Namespaces con ámbito de archivo (`namespace X;`), nullable y implicit usings habilitados.

## API disponible para el frontend

| Método | Ruta | Body | Respuesta |
|---|---|---|---|
| `POST` | `/Users` | `CreateUserRequest` (JSON): `firstName`, `lastName`, `address`, `city`, `birthDate` (`yyyy-MM-dd`), `email`, `phoneNumber`, `password` | `201` con el `Guid` del usuario, o `400` con un mensaje de error (texto) |

- No hay CORS configurado en `Program.cs`: el frontend en otro origen (p. ej. `http://localhost:4200`) necesitará `AddCors`/`UseCors` en la API o un proxy de desarrollo de Angular.
- No hay autenticación todavía (solo `UseAuthorization()` sin esquemas).

## Pendiente

- Lectura, modificación y borrado lógico de usuarios en repositorio/servicio/controlador.
- Estado inicial del usuario: se crea con `Status = None` (no se llama a `Activate()`).
- Sin autenticación (login/JWT) ni CORS.
