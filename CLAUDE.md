# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Estado del proyecto

- `backend/` — API ASP.NET Core (.NET 10), monolito modular. Hoy solo existe el módulo Users (auth con JWT + refresh tokens y perfil).
- `frontend/` — app Angular 22 (standalone, zoneless, signals) con Angular Material (tema M3 con los colores del Club Parque Sur en `src/styles.scss`), SCSS, routing, sin SSR. Tests con Vitest.
- El backend no tiene tests; no hay reglas de Cursor/Copilot.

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

## Comandos frontend (desde `frontend/`)

```bash
npm start                 # ng serve en http://localhost:4200
npm run build             # salida en dist/parque-sur
npm test -- --watch=false # Vitest una sola vez
npx ng test --include src/app/app.spec.ts --watch=false   # un solo fichero
```

Convenciones: sin `zone.js` (no añadir `provideZoneChangeDetection`), estado con `signal`/`computed`, componentes standalone sin sufijo `Component` (`App` en `app.ts`), control flow `@if/@for`, módulos de Material importados por componente. Prettier con comillas simples y `printWidth` 100.

### Estructura y sesión (frontend)

- `src/environment/` — `environment.ts` (producción) y `environment.development.ts`, sustituido vía `fileReplacements` en la configuración `development` (la que usa `ng serve`). `apiUrl` incluye `/api` (dev: `https://localhost:7272/api`).
- `src/app/types/` — interfaces de la API en camelCase (`user.type.ts`, `auth.type.ts`). Las fechas `DateOnly` llegan como string `yyyy-MM-dd`.
- `src/app/services/` — servicios HTTP que devuelven Observables. `AuthService` es el único que llama a `/api/Auth/*` y vuelca el resultado en `AuthStore`.
- `src/app/stores/` — estado con signals privados expuestos con `asReadonly()`/`computed`. `AuthStore`: `accessToken`, `refreshToken`, `user`, `roles` (del claim `role` del JWT) e `isAuthenticated`. Los dos tokens se persisten en `localStorage` (`parquesur.accessToken` / `parquesur.refreshToken`) y se rehidratan al construir el store.
- `src/app/interceptors/auth.interceptor.ts` — añade `Authorization: Bearer` y `X-Refresh-Token` a las peticiones a `apiUrl` (solo a esa URL). Ante un `401` (salvo login/register/refresh) llama a `AuthService.refresh()` (un único refresh compartido por peticiones concurrentes) y reintenta una vez; si el refresh falla, limpia la sesión.
- `app.config.ts` — `provideHttpClient(withInterceptors([authInterceptor]))` y `provideAppInitializer` con `AuthService.restoreSession()`: la app arranca con la sesión resuelta (limpia si el backend responde 4xx, conserva los tokens si la API no responde).
- `changePassword` hace login de nuevo con la contraseña nueva, porque el backend revoca todos los refresh tokens.
- Para depurar en el navegador (modo dev): `ng.ɵgetInjectorResolutionPath(ng.getInjector(document.querySelector('app-root')))[2]` es el injector raíz; `ng.ɵgetInjectorProviders(...)` da los tokens (`_AuthService`, `_AuthStore`).

### Pantallas, rutas y UI (frontend)

- `src/app/app.routes.ts` — todo lazy (`loadComponent`). **El orden importa**: primero `''` → `MainLayout` con `authGuard` (hijo `''` → `Home`), después `''` → `AuthLayout` con `guestGuard` (hijos `login`, `register`). Un padre con path `''` encaja con la URL vacía aunque ningún hijo lo haga, así que si el layout de auth fuese primero, `/` mostraría un layout vacío.
- `guards/auth.guards.ts` — `authGuard` (sin sesión → `/login?returnUrl=…`) y `guestGuard` (con sesión → `/`). `Login` recibe `returnUrl` como `input()` (`withComponentInputBinding`) y solo acepta rutas internas.
- `layouts/` — `AuthLayout` (móvil: pantalla completa; ≥600px: tarjeta con fondo de marca difuminado; ≥1024px: split-screen con panel de marca) y `MainLayout` (barra superior con avatar y menú "Cerrar sesión").
- `pages/` — `login`, `register` (2 pasos: cuenta → datos personales; tras registrarse hace login automático) y `home` (placeholder). Estilos comunes de los formularios en `pages/auth-form.scss`.
- Formularios con **Signal Forms** (`@angular/forms/signals`): `form(model, schema, { submission })`, `[formField]` en `matInput`, `[formRoot]` en `<form>`. Mensajes de error en español vía la opción `message` de cada validador; se muestra `field().errors()[0]?.message` en `mat-error`. Los límites espejo de `UserConstants` del backend están en `utils/validation.ts` (mantenerlos sincronizados). `utils/auth-errors.ts` traduce los `ProblemDetails` de la API.
- Diseño **mobile-first**: estilos base para móvil y `@media (min-width: 600px)` (tablet) / `(min-width: 1024px)` (desktop). Tema M3 con Inter, `color-scheme: light dark` (modo oscuro automático) y tokens propios en `:root` de `styles.scss` (`--space-*`, `--radius-*`, `--ease-out`, `--duration-*`). Usar siempre variables `--mat-sys-*` para los colores.
- **Colores del club**: azul `#003398` y negro `#010101`. Las paletas M3 están en `src/_theme-colors.scss` (generadas con `ng generate @angular/material:theme-color --primary-color="#003398" --neutral-color="#010101" --neutral-variant-color="#010101"`; no editar a mano). El terciario usa también la paleta azul (el generado era violeta) y en modo claro el primario se fija al azul exacto con `mat.theme-overrides` (M3 usaría el tono 40, `#3657bb`). `--club-blue` / `--club-black` en `:root` son colores fijos de marca (panel de marca, logo), independientes del modo claro/oscuro.
- **Logo**: `public/LOGO-PARQUE.svg` (un único trazado negro; lo "blanco" son huecos transparentes). Usar siempre `<app-club-logo [size]="px" [tone]="'blue' | 'black'" />` (`components/club-logo/`): pinta el escudo con `mask-image` sobre una placa blanca que rellena los huecos. Está en el panel de marca de login/registro, en su cabecera compacta (móvil/tablet) y en la barra superior. El favicon (`public/favicon.svg`) es el mismo trazado en `#003398` sobre placa blanca redondeada, generado desde `LOGO-PARQUE.svg`; si cambia el logo, hay que regenerarlo.
- Nombre visible del club/app: **"Parque Sur"** (con espacio) en títulos de pestaña (`Página · Parque Sur`), textos y marca ("CLUB / Parque Sur").
- Animaciones: solo CSS + `animate.enter`/`animate.leave` nativos (sin `@angular/animations`). Clases globales en `styles.scss`: `.reveal` con `style="--i: n"` para entradas escalonadas, `enter-*`/`leave-*` para `animate.enter`/`animate.leave`. Usar `animation-fill-mode: backwards` (no `both`) en las entradas. Cambio de ruta con View Transitions (`withViewTransitions({ skipInitialTransition: true })`). Todo se anula con `prefers-reduced-motion`.
- Fechas: `mat-datepicker` con `utils/dates.ts` → `provideSpanishDates()` (locale `es-AR`, `NativeDateAdapter` que parsea `dd/mm/aaaa`, textos del calendario en español). **Proveerlo en el componente o ruta que lo use, no en `app.config.ts`**: en la raíz arrastra el datepicker al bundle inicial (+400 kB). El modelo guarda `Date` y se serializa con `toIsoDate()` a `yyyy-MM-dd`. Los errores del datepicker (`matDatepickerParse`, …) no traen `message`: mapearlos en el componente.
- Teléfono: país + código de área + número en campos separados; `utils/phone.ts` (`PHONE_COUNTRIES`, `validatePhoneParts`, `composePhoneNumber`) compone el E.164 que guarda la API. Argentina (por defecto): área sin 0, número sin 15, 10 dígitos en total y se antepone el 9 de móvil (`+54 9 11 2345-6789` → `+5491123456789`).
- Signal Forms no permite atributos como `maxlength`/`required` en elementos con `[formField]` (error NG8022): usar los validadores del esquema, que ya ponen el atributo.
- Iconos: fuente Material Symbols Outlined (`App` fija `setDefaultFontSetClass('material-symbols-outlined')`).
- Pruebas en el navegador integrado: si el panel está oculto no se pintan fotogramas y las View Transitions bloquean la navegación; para pruebas funcionales, `delete Document.prototype.startViewTransition`. Si Vite responde `504 Outdated Optimize Dep`, reiniciar `ng serve`.
- **No ejecutar dos `ng serve` a la vez sobre este proyecto** (p. ej. 4200 y 4201): comparten la caché de Vite (`.angular/cache/<versión>/parque-sur/vite/deps`) y, cuando uno reoptimiza dependencias nuevas, el otro sirve una mezcla y el navegador carga dos copias de Angular Material. Síntomas: `NG0912: Component ID generation collision` y `mat-form-field must contain a MatFormFieldControl` (campos sin estilo). Solución: parar el servidor, borrar `.angular/cache/<versión>/parque-sur/vite` y volver a arrancar. Para probar, reutilizar el servidor del 4200 (config `frontend` de `.claude/launch.json`).

## Arquitectura backend

`ParqueSur.API` es el host único; cada módulo vive en `backend/Modules/<Módulo>/` dividido en capas:

- **Domain** — entidades, constantes de validación y excepciones de dominio. Tipos `internal`, visibles para Persistence vía `InternalsVisibleTo`. Referencia a Shared.
- **Persistence** — `UsersDbContext` (`IdentityDbContext<User, IdentityRole<Guid>, Guid>`), configuraciones `IEntityTypeConfiguration`, migraciones y el repositorio. Referencia a Domain y Contracts.
- **Application** — servicios que orquestan casos de uso y generación de JWT (`Authentication/`). Referencia a Persistence, Contracts y Shared.
- **Contracts** — tipos públicos: DTOs (`CreateUserRequest`, `UpdateProfileRequest`, `LoginRequest`, `ChangePasswordRequest`, `AuthTokensResponse`, `UserDto`) e interfaces (`IAuthService`, `IUsersService`, `IAuthRepository`, `IUsersRepository`).
- **Shared** (`Modules/Shared/ParqueSur.Shared`) — `DomainException` y `PersistenceException` (bases abstractas) y `OperationResult<T>` (para operaciones sin valor se usa `OperationResult<bool>`).

Registro de dependencias encadenado: cada capa expone `Add<Módulo><Capa>(IServiceCollection, IConfiguration)` en su `DependencyInjection.cs`. La API solo llama a `AddUsersApplication(...)`, que llama a `AddUsersPersistence(...)` (DbContext, `AddIdentityCore<User>` + roles + EF stores, repositorios).

### Flujo de una petición (Users)

- `AuthController` → `IAuthService` → `IAuthRepository` (credenciales y refresh tokens) / `IUsersRepository` (registro, `me`).
- `UsersController` → `IUsersService` → `IUsersRepository` (perfil del usuario autenticado).

- **Solo los repositorios usan `UserManager`**. Las escrituras de usuarios siempre pasan por `UserManager` (`CreateAsync`, `UpdateAsync`, `ChangePasswordAsync`), nunca por `dbContext.Users.Add/Update`, para que Identity hashee la contraseña, normalice email/username y aplique sus validaciones. El borrado es lógico (`user.Delete()` + `UpdateAsync`). Los refresh tokens sí se escriben con `UsersDbContext.RefreshTokens`.
- Los repositorios reciben/devuelven DTOs de Contracts; las entidades nunca salen de Persistence (mapeo en `Mappings/`).
- Errores: el dominio **lanza** excepciones (`DomainException`); los fallos de Identity se convierten en excepciones que heredan de `PersistenceException` (p. ej. `UserCreationFailedException` con la lista `Errors`). El servicio las captura y devuelve `OperationResult<T>`; el controlador traduce `IsSuccess`/`ErrorMessage` a HTTP.
- Logging con `[LoggerMessage]` en una clase `Extensions/LoggingExtensions.cs` por proyecto (EventId 1xxx en Persistence, 2xxx en Application).

### Convenciones del dominio (ver módulo Users)

- Entidades con constructor privado, factoría estática `Create(...)` que recibe todos los datos obligatorios y métodos `SetX(...)` que validan e **lanzan** excepciones de dominio. Cada setter actualiza `UpdatedAt`.
- Una clase de excepción por regla violada (`FirstNameMinLengthException`, …), con constructor primario, heredando de `DomainException`, con mensaje en inglés y propiedad `Value` con el valor recibido.
- Límites de longitud centralizados en `Constants/<Entidad>Constants.cs`; la configuración de EF los reutiliza para `HasMaxLength`.
- `User` hereda de `IdentityUser<Guid>`; `SetEmail` también asigna `UserName`. Soft delete vía `DeletedAt` + `UserStatus` (enum en `Enums/`, persistido como string).
- Namespaces con ámbito de archivo (`namespace X;`), nullable y implicit usings habilitados.

## API disponible para el frontend

| Método | Ruta | Auth | Entrada | Respuesta |
|---|---|---|---|---|
| `POST` | `/api/Auth/register` | — | `CreateUserRequest`: `firstName`, `lastName`, `address`, `city`, `birthDate` (`yyyy-MM-dd`), `gender` (`"Male"`/`"Female"`), `email`, `phoneNumber`, `password` | `201` con el `Guid`, o `400` |
| `POST` | `/api/Auth/login` | — | `LoginRequest`: `email`, `password` | `200` `AuthTokensResponse`, o `401` |
| `POST` | `/api/Auth/refresh` | — | header `X-Refresh-Token` | `200` `AuthTokensResponse` (par nuevo), o `401` |
| `POST` | `/api/Auth/logout` | Bearer | header `X-Refresh-Token` | `204` (idempotente) |
| `POST` | `/api/Auth/change-password` | Bearer | `ChangePasswordRequest`: `currentPassword`, `newPassword` | `204`, o `400` |
| `GET` | `/api/Auth/me` | Bearer | — | `200` `UserDto`, o `404` si no existe o está borrado |
| `PUT` | `/api/Users/me` | Bearer | `UpdateProfileRequest`: `firstName`, `lastName`, `address`, `city`, `birthDate`, `gender`, `phoneNumber` | `200` `UserDto`, o `400` |

`AuthTokensResponse`: `accessToken`, `accessTokenExpiresAt`, `refreshToken`, `refreshTokenExpiresAt`. Los enums viajan como string (`JsonStringEnumConverter` global en `Program.cs`); `Gender` está en `ParqueSur.Shared.Enums` porque lo usarán varios módulos. Los errores se devuelven como `ProblemDetails` (mensaje en `detail`); sin token válido, los endpoints Bearer devuelven `401`.

- CORS: política `Frontend` con los orígenes de `Cors:AllowedOrigins` (en Development, `http://localhost:4200`).
- **Access token**: JWT Bearer (`Authorization: Bearer <accessToken>`) generado por `JwtTokenGenerator` (Application) con claims `sub` (Id del usuario), `email`, `jti` y un `role` por cada rol de Identity (se leen en login y refresh, así que un rol nuevo se ve tras el siguiente refresh). La API valida con `MapInboundClaims = false` y `RoleClaimType = "role"` (usar `[Authorize(Roles = Roles.Admin)]`, constantes en `Users.Contracts/Authorization/Roles.cs`); los controladores obtienen el Id con `User.TryGetUserId(...)` (`API/Extensions/ClaimsPrincipalExtensions.cs`) y lo pasan como `Guid`. Application y Persistence no conocen `HttpContext`.
- **Refresh token**: 64 bytes aleatorios en base64url; el frontend lo guarda y lo envía en el header `X-Refresh-Token`. En BD (`Users.RefreshTokens`) solo se guarda su SHA-256 en hex. Cada `/refresh` rota el token (revoca el usado y emite uno nuevo); presentar un token ya revocado revoca todos los del usuario. Cambiar la contraseña también los revoca todos.
- Configuración en la sección `Jwt`: `Key`, `Issuer`, `Audience`, `AccessTokenExpirationMinutes` (15), `RefreshTokenExpirationDays` (7). `Jwt:Key` (mín. 32 caracteres, validado al arrancar) va en **user-secrets**, igual que la connection string.
- **Roles**: `IdentitySeeder` (hosted service en Persistence) crea al arrancar los roles de `Roles.All` que falten; es idempotente y, si falla (BD caída), solo registra el error. No se siembra ninguna cuenta: los roles se asignan a mano con `sql/assign-roles.sql` (completar `@UserId` y la lista `@Roles`; valida que el usuario y los roles existan y es idempotente).

## Modelo del club (acordado, pendiente de implementar)

Módulos nuevos `Sports` y `Members`, cada uno con su schema y la estructura de capas de Users. Entre módulos solo hay Ids (`Guid`), sin FK entre schemas; las validaciones cruzadas se hacen con interfaces de Contracts.

- **Sports**: `Sport`; `Category` (`SportId`, `Name`, `Gender`: `Male | Female | Mixed`, `MinAge?`/`MaxAge?`); `Mixed` solo si `MaxAge ≤ 10` (a partir de 10 años todas las categorías se separan por género). `SportFee` (monto que suma cada deporte a la cuota) con `ValidFrom`.
- **Members**:
  - `MembershipPlan` (tipo de socio: individual, familiar…; la cuota social con `ValidFrom`). Los planes son datos: un entrenador contratado es socio individual, y si el club le absorbe la cuota se le asigna p. ej. un plan "Personal bonificado" con monto 0. Sin descuentos familiares por ahora.
  - `Membership` (afiliación, la unidad que se cobra): plan, `HolderMemberId` (titular), estado `Pending → Active / Rejected`, `Active → Suspended / Cancelled`, `ReviewedByUserId`/`ReviewedAt`. **El alta la aprueba un Admin**.
  - `Member`: `MembershipId`, `MemberNumber`, `UserId?`. Los **menores de 15 años no tienen cuenta**: son `Member` sin `UserId` con sus propios `FirstName`, `LastName`, `BirthDate`, `Gender`. Cuando cumplen 15, un proceso diario avisa al titular (en la app; por email cuando haya servicio) para que el menor se registre y se vincule su `UserId`. "Menores a cargo" es un dato calculado.
  - `SportEnrollment`: `MemberId`, `SportId`, `CategoryId` (categoría base), fechas y estado; **requiere aprobación** (normalmente inmediata en la atención al público). Una sola inscripción activa por socio y deporte; se valida género y edad de la categoría. Jugar en categorías superiores es reglamento de cada competencia y no se modela.
  - Roles del club (todo el personal debe ser socio): `CoachAssignment` (`MemberId`, `CategoryId`/`SportId`, `HeadCoach | Assistant`, `From`/`To`) y `ClubPosition` (`MemberId`, `President | Treasurer | …`, `From`/`To`). Son datos del dominio con historial, distintos de los roles de Identity (que son permisos).
- **Cuota** de una afiliación en un mes = plan vigente + Σ `SportFee` vigente por cada inscripción activa de cada miembro. La facturación (cuotas generadas, pagos) irá en un módulo `Billing` posterior.

## Pendiente

- Recuperación de contraseña (forgot/reset): pendiente de tener servicio de envío de email.
- Cambio de email del usuario (es también el `UserName` de login) y borrado lógico desde la API.
- Estado inicial del usuario: se crea con `Status = None` (no se llama a `Activate()`); el login no comprueba `Status`.
- Sin lockout por intentos fallidos en el login ni limpieza de refresh tokens caducados/revocados.
- Registro con confirmación por email (hoy se confirma automáticamente: tras registrarse se inicia sesión).
- Frontend: pantalla y servicio de perfil (`PUT /api/Users/me`), cambio de contraseña en UI; `Home` es un placeholder.
- Gestión de roles desde la API (hoy solo con `sql/assign-roles.sql`).