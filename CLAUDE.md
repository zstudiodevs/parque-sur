# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Estado del proyecto

- `backend/` — API ASP.NET Core (.NET 10), monolito modular. Módulos: Users (auth con JWT + refresh tokens, perfil y roles), Sports (deportes, categorías y aranceles) y Members (planes, afiliaciones y miembros; etapa 1).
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

Migraciones EF Core: un `DbContext` por módulo (`UsersDbContext`, `SportsDbContext`, `MembersDbContext`). Para otro módulo, cambiar `Users` por `Sports`/`Members` en `--project` y `--context`:

```bash
dotnet ef migrations add <Nombre> --project Modules/Users/ParqueSur.Users.Persistence --startup-project ParqueSur.API --context UsersDbContext --output-dir Migrations
```

```bash
dotnet ef database update --project Modules/Users/ParqueSur.Users.Persistence --startup-project ParqueSur.API --context UsersDbContext
```

Si la API está corriendo, tiene bloqueadas las DLL de `bin/Debug` y el build falla (`MSB3027 … bloqueado por ParqueSur.API`): pararla o añadir `--configuration Release`.

Nota: `dotnet` no está en el PATH de las shells de Claude en esta máquina; usar la ruta completa `"/c/Program Files/dotnet/dotnet.exe"` (Bash) o `& "C:\Program Files\dotnet\dotnet.exe"` (PowerShell).

### Configuración

- Connection string `ConnectionStrings:DefaultConnection` (SQL Server). El valor real está en **user-secrets** del proyecto `ParqueSur.API`; en los `appsettings*.json` está vacío. Los user-secrets solo se cargan en `Development` (que es el entorno por defecto de `dotnet ef`).
- Cada módulo usa su propio schema (`Users`, `Sports`, `Members`) y su propia tabla `__EFMigrationsHistory` dentro de ese schema, compartiendo la misma base de datos.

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
- `src/app/types/` — interfaces de la API en camelCase (`user.type.ts`, `auth.type.ts` con `ROLES`, `fee.type.ts` (`Fee`: monto con vigencia, común a aranceles y cuotas), `sport.type.ts`, `membership.type.ts`). Las fechas `DateOnly` llegan como string `yyyy-MM-dd`; los enums, como string.
- `src/app/services/` — servicios HTTP que devuelven Observables. `AuthService` es el único que llama a `/api/Auth/*` y vuelca el resultado en `AuthStore`; `UsersService` (`PUT /api/Users/me`) también vuelca el perfil guardado en el store. `SportsService` (`/api/Sports`), `PlansService` (`/api/Plans`) y `MembershipsService` (`/api/Memberships`; métodos `*Mine`/`*My*` = autogestión, el resto = administración), `EnrollmentsService` (inscripciones, mismas convenciones) no tienen store: las pantallas cargan con `rxResource`.
- `src/app/stores/` — estado con signals privados expuestos con `asReadonly()`/`computed`. `AuthStore`: `accessToken`, `refreshToken`, `user`, `roles` (del claim `role` del JWT), `isAdmin` e `isAuthenticated`. Los dos tokens se persisten en `localStorage` (`parquesur.accessToken` / `parquesur.refreshToken`) y se rehidratan al construir el store.
- `src/app/interceptors/auth.interceptor.ts` — añade `Authorization: Bearer` y `X-Refresh-Token` a las peticiones a `apiUrl` (solo a esa URL). Ante un `401` (salvo login/register/refresh) llama a `AuthService.refresh()` (un único refresh compartido por peticiones concurrentes) y reintenta una vez; si el refresh falla, limpia la sesión.
- `app.config.ts` — `provideHttpClient(withInterceptors([authInterceptor]))` y `provideAppInitializer` con `AuthService.restoreSession()`: la app arranca con la sesión resuelta (limpia si el backend responde 4xx, conserva los tokens si la API no responde).
- `changePassword` hace login de nuevo con la contraseña nueva, porque el backend revoca todos los refresh tokens.
- Para depurar en el navegador (modo dev): `ng.ɵgetInjectorResolutionPath(ng.getInjector(document.querySelector('app-root')))[2]` es el injector raíz; `ng.ɵgetInjectorProviders(...)` da los tokens (`_AuthService`, `_AuthStore`).

### Pantallas, rutas y UI (frontend)

- `src/app/app.routes.ts` — todo lazy (`loadComponent`). **El orden importa**: primero `''` → `MainLayout` con `authGuard` (hijo `''` → `Home`), después `''` → `AuthLayout` con `guestGuard` (hijos `login`, `register`). Un padre con path `''` encaja con la URL vacía aunque ningún hijo lo haga, así que si el layout de auth fuese primero, `/` mostraría un layout vacío.
- `guards/auth.guards.ts` — `authGuard` (sin sesión → `/login?returnUrl=…`), `guestGuard` (con sesión → `/`) y `adminGuard` (sin rol `Admin` → `/`; va debajo de `authGuard`).
- **Administración** (`pages/admin/`, rutas hijas de `MainLayout` bajo `admin` con `adminGuard`; sección "Administración" (Panel, Afiliaciones, Inscripciones, Planes, Deportes) de la navegación solo si `isAdmin()`): panel (`/admin`, `pages/admin/dashboard/`: secciones con rejillas de `<app-stat-card>`; "Para revisar" (afiliaciones, miembros e inscripciones pendientes, resaltadas si hay; "Todo al día" si no), "Avisos" (`<app-dashboard-alerts>`, desde `…/stats/alerts`; la sección solo aparece si hay alguno o si falló) y "Club" (socios activos, afiliaciones suspendidas, desde `GET /api/Memberships/stats`; menores sin cuenta y socios por plan, género y franja de edad, desde `…/stats/composition`); "Ingresos estimados" (total + `<app-bar-list>` por plan y por deporte) desde `…/stats/revenue`; "Deportes" (inscriptos activos, barras por deporte con los pendientes y las categorías activas sin inscriptos) desde `GET /api/Enrollments/stats`; "Evolución" (altas y bajas del mes con su variación, tiempo medio de aprobación y `<app-column-chart>` de los últimos 6 meses) desde `…/stats/trends`; cada bloque tiene su `rxResource` y falla por separado; cada tarjeta enlaza al listado ya filtrado.), deportes (`/admin/sports`, `/admin/sports/:id`), planes (`/admin/plans`, `/admin/plans/:id`) y afiliaciones (`/admin/memberships` con pestañas Pendientes/Todas, filtro de estado, "Con miembros pendientes", búsqueda con debounce y `mat-paginator` en español vía `provideSpanishPaginator()` de `utils/paginator.ts`; `/admin/memberships/:id` para aprobar/rechazar, suspender/reactivar/cancelar y gestionar miembros e inscripciones) e inscripciones (`/admin/enrollments`: pendientes/todas por deporte y estado, aprobar y rechazar desde la lista). El detalle del deporte muestra los inscriptos por categoría. Los `:id` llegan como `input()`. Rechazos con motivo en el genérico `RejectDialog` (recibe `save`). Altas/ediciones en diálogos de `pages/admin/dialogs/` (`MatDialog` + Signal Forms, se cierran con el objeto guardado). `FeeDialog` recibe `save` (el diálogo no conoce el recurso) y `pages/admin/fee-section/` (`<app-fee-section>`) pinta el monto vigente y el historial; ambos se usan para aranceles de deportes y cuotas de planes. Confirmaciones con `confirm(dialog, data)` de `components/confirm-dialog/` (foco inicial en "Cancelar"); resultados de acciones con `MatSnackBar`. Montos en `utils/money.ts` (`formatMoney`, `parseAmount` que entiende `15.000,50`); edades de categorías en `utils/sports.ts`; estados, etiquetas y `describePlan` de afiliaciones en `utils/membership.ts`. `Login` recibe `returnUrl` como `input()` (`withComponentInputBinding`) y solo acepta rutas internas; sin `returnUrl` (o si es `/`), los Admin aterrizan en el panel (`/admin`) y el resto en `/`.
- **Mis categorías** (`pages/coach/`, `/coach`, sección "Entrenador" de la navegación solo si entrena alguna categoría): panel del entrenador con `GET /api/Coaches/me`: inscriptos activos, pendientes y cantidad de categorías (`<app-stat-card>`) y, por deporte, un `<app-bar-list>` con los inscriptos activos de cada categoría (edades, rol y pendientes como detalle). Sin asignaciones explica que las carga la administración. `MainLayout` resuelve si el usuario entrena (misma llamada, una vez por sesión) y se lo pasa a `<app-side-nav>`/`<app-bottom-bar>` como `isCoach`; tras el login, un entrenador que no sea Admin aterriza en `/coach`. Los entrenadores se asignan desde el detalle del deporte (Admin): cada categoría muestra los suyos y tiene "Asignar entrenador" en su menú (`CoachDialog`: email, categoría, rol, desde), y la sección "Entrenadores" lista los vigentes y programados con "Quitar".
- **Mi perfil** (`pages/profile/`, `/profile`, en la navegación y en el menú del avatar): edita los datos personales (el email se muestra, pero no se puede cambiar) con el modelo en un `linkedSignal` del usuario del store (tras guardar se reinicia solo y `form().reset()` limpia dirty/touched; "Guardar" solo con cambios) y cambia la contraseña (error de contraseña actual incorrecta en su campo).
- **Mi afiliación** (`pages/my-membership/`, `/membership`, en la navegación para todos): sin afiliación viva ofrece los planes públicos para solicitar (el familiar deshabilitado si el usuario es menor de 18) y muestra el motivo de un rechazo; con afiliación muestra estado, cuota total con su detalle, número de socio y el grupo con sus deportes. Solo el titular suma (adulto por email o menor de 15) y quita miembros, y retira la solicitud pendiente; inscribe a deportes a cualquiera del grupo, y cada socio con cuenta se inscribe a sí mismo (botón "Inscribir a un deporte" de la sección). Componentes compartidos con administración en `components/membership/`: `<app-member-list mode="holder|admin|readonly" [selfUserId]>` (miembros con sus inscripciones y las acciones que correspondan a cada rol), `<app-fee-breakdown>` (cuota social + aranceles = total), `EnrollDialog` (deporte y categoría; deshabilita, con el motivo, las categorías que no aceptan el género o la edad deportiva del miembro, con `categoryMismatch` de `utils/membership.ts`; también sirve para cambiar de categoría), `AccountMemberDialog` y `MinorDialog` (todos reciben `save`).
- **Filtros por query params**: `MembershipsList` (`view`, `status`, `pendingMembers`) y `EnrollmentsList` (`view`, `status`, `sportId`) leen su filtro inicial de la URL con `input(…, { alias })` + `linkedSignal`, validado con `oneOf`/`isTrue` de `utils/query-params.ts` (valores desconocidos se ignoran). Cambiar el filtro en pantalla no reescribe la URL.
- **Columnas**: `<app-column-chart [items] ariaLabel [loading] [error]>` (`components/column-chart/`): columnas verticales de una serie en el tiempo (`ColumnItem`: `label`, `value`, `title?` para el tooltip), proporcionales al máximo, con la cifra encima; la última (período en curso) en el color de acento y el resto atenuadas. HTML/CSS, sin librería de gráficos.
- **Barras**: `<app-bar-list [items] ariaLabel emptyText [loading] [error]>` (`components/bar-list/`): barras horizontales de una serie (sin leyenda), proporcionales al máximo, en el orden de `items` (`BarItem`: `label`, `value`, `valueLabel?` ya formateado, `detail?`, `link?`), con la cifra rotulada y `title` por fila.
- **Indicadores**: `<app-stat-card label icon [value] hint link [queryParams] [tone] [format] [delta] [loading] [error]>` (`components/stat-card/`) — etiqueta, cifra grande (dígitos proporcionales; `formatStat`: miles con punto y, desde 10.000, "12,9 mil"/"1,2 M" sin `notation: 'compact'`, que en es-AR da "k" o "mil" según ICU) y texto opcional; `format="money"` muestra pesos sin decimales (abreviados desde el millón, "$ 1,2 M") y `format="hours"` una duración ("5 h", "2,5 días"); `delta` (`StatDelta`: `value`, `label` como "vs agosto", `goodWhen: 'up' | 'down'`) muestra la variación con flecha, signo y texto, en color de acento si es buena y de error si es mala; con `link` (+ `queryParams`) la tarjeta entera navega; `tone="attention"` la resalta con el tono de los badges pendientes; `loading` pinta un esqueleto y `error` muestra "—" con el mensaje. Reutilizarlo para cada cifra nueva del panel (una consulta agregada por módulo, p. ej. `…/stats`, en lugar de paginar listados para contar).
- Estilos compartidos: `pages/page.scss` (cabecera, secciones, `surface`, `badge` con tonos `positive`/`pending`/`negative`, estados vacíos, alertas) para las pantallas con sesión, y `components/dialog-form.scss` para los diálogos con formulario.
- `layouts/` — `AuthLayout` (móvil: pantalla completa; ≥600px: tarjeta con fondo de marca difuminado; ≥1024px: split-screen con panel de marca) y `MainLayout`. Navegación del `MainLayout` según el ancho, con los destinos definidos una sola vez en `layouts/main-layout/nav-items.ts` (`ACCOUNT_NAV`: Inicio, Mi afiliación, Mi perfil; `ADMIN_NAV`: Panel, Afiliaciones, Inscripciones, Planes, Deportes; `COACH_NAV`: Mis categorías, solo si entrena; orden: administración, entrenador, cuenta; añadir ahí cada pantalla nueva):
  - **Móvil (<600px)**: barra superior (marca + avatar con el menú de usuario: Mi perfil, Cerrar sesión) y `<app-bottom-bar>` fija abajo (el contenido reserva su alto). Si no caben (Admin), `bottomBarItems` deja los 3 primeros de administración y el resto en "Más" (`mat-menu` hacia arriba), marcado activo si el destino actual está dentro.
  - **Tablet (600–1023px)**: `<app-side-nav>` compacto (rail de 88px: icono con píldora indicadora y etiqueta corta `shortLabel`; secciones separadas por una línea, con el título solo para lectores de pantalla).
  - **Desktop (≥1024px)**: el mismo `<app-side-nav>` expandido (256px): marca, títulos de sección (Administración primero si es Admin, luego Mi cuenta), destinos en fila con la píldora a todo el ancho y el usuario abajo (abre el mismo menú de usuario, que recibe como input).
  - Destino activo con `routerLinkActive` + `ariaCurrentWhenActive` (`exact` en `/` y `/admin`) e icono relleno (eje `FILL` de Material Symbols, por eso la fuente se carga con `css2?family=Material+Symbols+Outlined:FILL@0..1`). Los enlaces llevan `aria-label` con la etiqueta completa. Estilo común de los destinos en `nav-link.scss`. Barra superior, rail/sidenav y barra inferior tienen `view-transition-name` propio: en los cambios de ruta solo se anima el contenido.
- `pages/` — `login`, `register` (2 pasos: cuenta → datos personales; tras registrarse hace login automático), `home` (placeholder), `profile`, `my-membership` y `admin/`. Estilos comunes de los formularios de auth en `pages/auth-form.scss`.
- Formularios con **Signal Forms** (`@angular/forms/signals`): `form(model, schema, { submission })`, `[formField]` en `matInput`, `[formRoot]` en `<form>`. Mensajes de error en español vía la opción `message` de cada validador; se muestra `field().errors()[0]?.message` en `mat-error`. Los límites espejo de `UserConstants` y de las constantes de Sports (`SPORT_LIMITS`, `MIXED_CATEGORY_MAX_AGE`) y Members (`MEMBERSHIP_LIMITS`) están en `utils/validation.ts` (mantenerlos sincronizados). `utils/auth-errors.ts` traduce los `ProblemDetails` de Users (login, registro, perfil y cambio de contraseña: status fijo y `detail` en inglés); `utils/api-errors.ts` (`toApiErrorMessage`) el resto, por su extensión `code` (añadir allí el mensaje en español de cada código nuevo) y si no, por status. Desenvuelve el `cause` con que `rxResource` envuelve los `HttpErrorResponse`.
- `rxResource`: leer `value()` solo tras `hasValue()` (en estado de error lanza). En números del modelo de Signal Forms se usan strings y se parsean al enviar (los inputs vacíos no dan `null` de forma fiable).
- Angular elimina los espacios en blanco entre elementos: `<strong>…</strong> <span>…</span>` se pega; usar `&nbsp;` dentro del elemento.
- Diseño **mobile-first**: estilos base para móvil y `@media (min-width: 600px)` (tablet) / `(min-width: 1024px)` (desktop). Tema M3 con Inter, `color-scheme: light dark` (modo oscuro automático) y tokens propios en `:root` de `styles.scss` (`--space-*`, `--radius-*`, `--ease-out`, `--duration-*`). Usar siempre variables `--mat-sys-*` para los colores.
- **Colores del club**: azul `#003398` y negro `#010101`. Las paletas M3 están en `src/_theme-colors.scss` (generadas con `ng generate @angular/material:theme-color --primary-color="#003398" --neutral-color="#010101" --neutral-variant-color="#010101"`; no editar a mano). El terciario usa también la paleta azul (el generado era violeta) y en modo claro el primario se fija al azul exacto con `mat.theme-overrides` (M3 usaría el tono 40, `#3657bb`). `--club-blue` / `--club-black` en `:root` son colores fijos de marca (panel de marca, logo), independientes del modo claro/oscuro.
- **Logo**: `public/LOGO-PARQUE.svg` (un único trazado negro; lo "blanco" son huecos transparentes). Usar siempre `<app-club-logo [size]="px" [tone]="'blue' | 'black'" />` (`components/club-logo/`): pinta el escudo con `mask-image` sobre una placa blanca que rellena los huecos. Está en el panel de marca de login/registro, en su cabecera compacta (móvil/tablet) y en la barra superior. El favicon (`public/favicon.svg`) es el mismo trazado en `#003398` sobre placa blanca redondeada, generado desde `LOGO-PARQUE.svg`; si cambia el logo, hay que regenerarlo.
- Nombre visible del club/app: **"Parque Sur"** (con espacio) en títulos de pestaña (`Página · Parque Sur`), textos y marca ("CLUB / Parque Sur").
- Animaciones: solo CSS + `animate.enter`/`animate.leave` nativos (sin `@angular/animations`). Clases globales en `styles.scss`: `.reveal` con `style="--i: n"` para entradas escalonadas, `enter-*`/`leave-*` para `animate.enter`/`animate.leave`. Usar `animation-fill-mode: backwards` (no `both`) en las entradas. Cambio de ruta con View Transitions (`withViewTransitions({ skipInitialTransition: true })`). Todo se anula con `prefers-reduced-motion`.
- Fechas: `mat-datepicker` con `utils/dates.ts` → `provideSpanishDates()` (locale `es-AR`, `NativeDateAdapter` que parsea `dd/mm/aaaa`, textos del calendario en español). **Proveerlo en el componente o ruta que lo use, no en `app.config.ts`**: en la raíz arrastra el datepicker al bundle inicial (+400 kB). El modelo guarda `Date` y se serializa con `toIsoDate()` a `yyyy-MM-dd`. Los errores del datepicker (`matDatepickerParse`, …) no traen `message`: mapearlos en el componente.
- Teléfono: país + código de área + número en campos separados; `utils/phone.ts` (`PHONE_COUNTRIES`, `validatePhoneParts`, `composePhoneNumber`) compone el E.164 que guarda la API; `splitPhoneNumber` hace lo inverso para precargar un formulario (el largo del área se estima, pero cualquier reparto recompone el mismo número). Argentina (por defecto): área sin 0, número sin 15, 10 dígitos en total y se antepone el 9 de móvil (`+54 9 11 2345-6789` → `+5491123456789`).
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
- **Shared** (`Modules/Shared/ParqueSur.Shared`) — excepciones base abstractas (`DomainException`, `PersistenceException` y sus derivadas `NotFoundException` → 404, `ConflictException` → 409 y `ForbiddenException` → 403), `OperationResult<T>` (para operaciones sin valor se usa `OperationResult<bool>`), `Pagination/PagedResult<T>` y enums compartidos entre módulos (`Enums/Gender`, `Enums/CategoryGender`). Los enums propios de un módulo van en su Contracts (`Members.Contracts/Enums`) y su Domain referencia a Contracts para usarlos.

Registro de dependencias encadenado: cada capa expone `Add<Módulo><Capa>(IServiceCollection, IConfiguration)` en su `DependencyInjection.cs`. La API llama a `AddUsersApplication(...)`, `AddSportsApplication(...)` y `AddMembersApplication(...)`, que llaman a su `Add<Módulo>Persistence(...)` (DbContext, repositorios; Users además `AddIdentityCore<User>` + roles + EF stores).

**Entre módulos**: solo Ids (`Guid`), sin FK entre schemas. Cuando un módulo necesita datos de otro, lo lee con una interfaz pública de su Contracts, usada desde **Application** (no desde el repositorio). Hoy: `IUserDirectory` (`Users.Contracts/Directory`, implementada en Users.Persistence): `FindByEmail`, `GetById`, `GetByIds`, `SearchIds`, devuelve `UserSummaryDto` (nombre, email, nacimiento, género) solo de usuarios no borrados; e `ISportsCatalog` (`Sports.Contracts/Catalog`, implementada en Sports.Persistence): `GetCategories` (con deporte, género, edades y si está disponible) y `GetSports` (nombre y arancel vigente) y `GetAllSports` (todo el catálogo con sus categorías, incluidos los inactivos). En Members, `MembershipEnricher` (Application) las usa para completar todas las respuestas.

### Flujo de una petición (Users)

- `AuthController` → `IAuthService` → `IAuthRepository` (credenciales y refresh tokens) / `IUsersRepository` (registro, `me`).
- `UsersController` → `IUsersService` → `IUsersRepository` (perfil del usuario autenticado).

- **Solo los repositorios usan `UserManager`**. Las escrituras de usuarios siempre pasan por `UserManager` (`CreateAsync`, `UpdateAsync`, `ChangePasswordAsync`), nunca por `dbContext.Users.Add/Update`, para que Identity hashee la contraseña, normalice email/username y aplique sus validaciones. El borrado es lógico (`user.Delete()` + `UpdateAsync`). Los refresh tokens sí se escriben con `UsersDbContext.RefreshTokens`.
- Los repositorios reciben/devuelven DTOs de Contracts; las entidades nunca salen de Persistence (mapeo en `Mappings/`).
- Errores: el dominio **lanza** excepciones (`DomainException`); los fallos de Identity se convierten en excepciones que heredan de `PersistenceException` (p. ej. `UserCreationFailedException` con la lista `Errors`). El servicio las captura y devuelve `OperationResult<T>`; el controlador traduce `IsSuccess`/`ErrorMessage` a HTTP.
- En módulos nuevos (Sports, Members), el servicio usa `OperationResult<T>.Failure(exception)`, que deduce `ErrorType` (`NotFound`/`Conflict`/`Forbidden`/`Validation`) de la clase base y fija `ErrorCode` = nombre de la excepción sin `Exception`; el controlador responde con `this.ToProblem(result)` (`API/Extensions/OperationResultExtensions.cs`): 404/409/403/400 y el código en la extensión `code` del `ProblemDetails`, que traduce el frontend. Users sigue con `Failure(message)` y status fijo por endpoint.
- Logging con `[LoggerMessage]` en una clase `Extensions/LoggingExtensions.cs` por proyecto. EventId: Users 1xxx (Persistence) / 2xxx (Application); Sports 3xxx / 4xxx; Members 5xxx / 6xxx.
- `SqlQueryRaw`: no encadenar operadores LINQ (`SingleAsync`, `First`…) si el SQL no admite subconsultas (p. ej. `NEXT VALUE FOR`): EF lo envuelve en una. Usar `ToListAsync()` y resolver en memoria.
- Probar la API con `curl` desde Git Bash: los acentos en `-d '…'` llegan mal (400 de deserialización); usar un fichero UTF-8 con `--data-binary @archivo`.

### Módulo Sports

- `Sport` es el **agregado raíz**: categorías (`Category`) y aranceles (`SportFee`) solo se crean/modifican a través de él (`AddCategory`, `UpdateCategory`, `AddFee`, `RemoveFee`…), que valida la unicidad de categoría (nombre + género, sin distinguir mayúsculas) y el orden de los aranceles. El repositorio carga el agregado completo (`Include` + `AsSplitQuery`). Los Id los genera el dominio (`ValueGeneratedNever`) para que EF marque como `Added` los hijos nuevos.
- Reglas: categoría `Mixed` solo con `MaxAge ≤ CategoryConstants.MixedMaxAge` (10); edades = **edad deportiva** (edad al 31/12: `SportAge.For(birthDate, year)` en Contracts), `null` = sin límite. Un arancel nuevo debe empezar después del último (el historial no se reescribe) y solo se quitan los que aún no empezaron; el vigente es el último con `ValidFrom ≤ hoy`. Deportes y categorías no se borran: se desactivan.
- Lectura para cualquier usuario con sesión (los inactivos solo los ve Admin); escritura solo `Admin`.

### Módulo Members (afiliaciones e inscripciones a deportes)

- **`MembershipPlan`** (agregado, mismas reglas de cuotas que `Sport`/`SportFee` con `PlanFee`): `Kind` `Individual | Family` (no cambia tras crearlo), `IsPublic` (se ofrece en la autogestión; los no públicos, p. ej. "Personal bonificado" con cuota 0, solo los asigna un Admin), `IsActive`.
- **`Membership`** (agregado de sus `Member`): la unidad que se aprueba y se cobra. Estados `Pending → Active / Rejected (con motivo) / Withdrawn (la retira el socio)`, `Active ⇄ Suspended`, `Active/Suspended → Cancelled`. Pending/Active/Suspended son **vivas**.
- **Fechas de ciclo de vida** (migración `AddLifecycleDates`, con los datos anteriores completados de forma aproximada): `Member.ApprovedAt` (al aprobarse o si nace aprobado; `null` si nunca fue socio) y `Member.RemovedAt` (baja o fin de la afiliación); `Membership.ReviewedAt` (aprobación o rechazo) y `Membership.EndedAt` (rechazo, retiro o cancelación). Las bajas del panel solo cuentan miembros con `ApprovedAt`.
- **`Member`**: con cuenta (`UserId`; sus datos personales viven en Users y el servicio los completa en las respuestas) o **menor de 15 sin cuenta** (nombre, apellido, nacimiento y género propios; solo en planes familiares). Estados `Pending → Active / Rejected`, `→ Removed` (baja del grupo; el titular no se puede quitar) y `Ended` (al terminar la afiliación). Pending/Active son vivos.
- Reglas: un usuario en **una sola afiliación viva** (409 `UserAlreadyMember`; respaldo: índice único filtrado en `Members.UserId` para miembros vivos). Plan individual = solo el titular. Titular de un plan familiar **≥ 18** (edad real, `Age.On` de Members.Contracts, que también usa Application). **Solo el titular** gestiona el grupo desde la autogestión (403 `NotMembershipHolder`); los adultos se suman por el email de su cuenta.
- **Aprobación**: lo que pide el socio queda pendiente; lo que da de alta un Admin (ventanilla, miembros agregados a una afiliación activa) nace aprobado. Al aprobar una afiliación se aprueban sus miembros pendientes y el Admin puede cambiarle el plan. Los miembros que el titular agrega a una afiliación activa se aprueban de a uno.
- **Número de socio**: secuencia `Members.MemberNumbers` de SQL Server; se asigna al aprobar a cada miembro (titular primero, luego por fecha de alta).
- **`SportEnrollment`** (dentro de cada `Member`, parte del agregado `Membership`): `SportId` y `CategoryId` (categoría base; jugar en categorías superiores es reglamento de cada competencia y no se modela). Estados `Pending → Active / Rejected (con motivo)`, `→ Ended` (baja, retiro de la solicitud, o el miembro dejó el grupo / terminó la afiliación). Reglas: afiliación y miembro **activos**; **una inscripción viva por socio y deporte** (respaldo: índice único filtrado); la categoría debe estar disponible y aceptar el **género** (o ser mixta) y la **edad deportiva** del miembro (`SportAge` de Sports.Contracts, calculada en Application). Lo pide el socio → pendiente; lo da de alta un Admin → activa. El titular inscribe a cualquiera del grupo; cada socio con cuenta, a sí mismo (403 `CannotManageMember`). El Admin puede **cambiar la categoría** (mismo deporte, mismas reglas), conservando la inscripción.
- **`CoachAssignment`** (agregado propio, tabla `Members.CoachAssignments`): un socio (`MemberId`, FK a `Members`) entrena una categoría (`SportId`/`CategoryId` de Sports) con rol `HeadCoach | Assistant` desde `From` hasta `To` (inclusive; `null` mientras sigue). **Es entrenador quien tiene alguna asignación vigente** (`From ≤ hoy ≤ To`): no es un rol de Identity. Reglas: el usuario (por el email de su cuenta) tiene que ser **miembro activo de una afiliación activa** (400 `CoachNotActiveMember`; si deja de serlo, sus asignaciones dejan de contar aunque no se hayan terminado); categoría y deporte activos (400 `CoachCategoryNotAvailable`); no dos asignaciones sin terminar del mismo socio a la misma categoría (409 `CoachAlreadyAssigned`; respaldo: índice único filtrado `[To] IS NULL`). Quitar a un entrenador (`End`) pone `To` = ayer (queda el historial); si todavía no había empezado (o empezaba hoy), la asignación se borra. Los conteos del panel del entrenador son los mismos que los del detalle del deporte (inscripciones vivas por categoría).
- **Cuota** de la afiliación (`MembershipDto.MonthlyTotal`) = cuota vigente del plan + arancel vigente del deporte de cada inscripción **activa** (`SportFees`); la calcula `MembershipEnricher`. El ingreso estimado del panel (`MembershipsService.GetRevenueAsync`) aplica la misma regla a todas las afiliaciones activas: si cambia, cambiar ambos.
- `GET /api/Memberships/me` devuelve la afiliación viva o, si no hay, la última en la que el usuario fue titular (para mostrar, p. ej., el motivo de un rechazo); 404 `NoMembership` si nunca tuvo.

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
| `GET` | `/api/Sports?includeInactive=` | Bearer (inactivos: Admin) | — | `200` `SportDto[]`, o `403` |
| `GET` | `/api/Sports/{id}` | Bearer | — | `200` `SportDto` (Admin recibe también lo inactivo), o `404` |
| `POST` / `PUT` | `/api/Sports`, `/api/Sports/{id}` | Admin | `{ name }` | `201`/`200` `SportDto`, `400`, `404` o `409` (nombre repetido) |
| `POST` | `/api/Sports/{id}/activate` · `/deactivate` | Admin | — | `200` `SportDto`, o `404` |
| `POST` / `PUT` | `/api/Sports/{id}/categories`, `/categories/{categoryId}` | Admin | `SaveCategoryRequest`: `name`, `gender` (`Male`/`Female`/`Mixed`), `minAge?`, `maxAge?` | `201`/`200` `CategoryDto`, `400` o `404` |
| `POST` | `/api/Sports/{id}/categories/{categoryId}/activate` · `/deactivate` | Admin | — | `200` `CategoryDto`, o `404` |
| `GET` / `POST` | `/api/Sports/{id}/fees` | Admin | `AddSportFeeRequest`: `amount`, `validFrom` | `200` `SportFeeDto[]` (más reciente primero) / `201` `SportFeeDto`, `400` o `404` |
| `DELETE` | `/api/Sports/{id}/fees/{feeId}` | Admin | — | `204`, `400` (ya empezó) o `404` |
| `GET` | `/api/Plans?includeAll=` | Bearer (`includeAll`: Admin) | — | `200` `PlanDto[]` (sin `includeAll`: activos y públicos), o `403` |
| `GET` / `POST` / `PUT` | `/api/Plans/{id}`, `/api/Plans`, `/api/Plans/{id}` | Admin | `CreatePlanRequest`: `name`, `kind`, `description?`, `isPublic` (`PUT` sin `kind`) | `200`/`201` `PlanDto`, `400`, `404` o `409` |
| `POST` | `/api/Plans/{id}/activate` · `/deactivate` | Admin | — | `200` `PlanDto` |
| `GET` / `POST` / `DELETE` | `/api/Plans/{id}/fees`, `/fees/{feeId}` | Admin | `AddPlanFeeRequest`: `amount`, `validFrom` | como los aranceles de Sports |
| `GET` | `/api/Memberships/me` | Bearer | — | `200` `MembershipDto`, o `404` (`NoMembership`) |
| `POST` | `/api/Memberships/me` | Bearer | `{ planId }` (plan activo y público) | `200` `MembershipDto` pendiente, `400` o `409` |
| `POST` | `/api/Memberships/me/withdraw` | Bearer (titular) | — | `200`, `400` o `403` |
| `POST` | `/api/Memberships/me/members/account` · `/minor` | Bearer (titular) | `{ email }` · `AddMinorRequest`: `firstName`, `lastName`, `birthDate`, `gender` | `200` `MembershipDto`, `400`, `403`, `404` o `409` |
| `DELETE` | `/api/Memberships/me/members/{memberId}` | Bearer (titular) | — | `200`, `400`, `403` o `404` |
| `GET` | `/api/Memberships/stats` | Admin | — | `200` `MembershipStatsDto`: `activeMembers` (miembros activos de afiliaciones activas; no cuenta las suspendidas), `activeMemberships`, `suspendedMemberships`, `pendingMemberships`, `pendingMembers` (de afiliaciones activas), `pendingEnrollments` |
| `GET` | `/api/Memberships/stats/revenue` | Admin | — | `200` `RevenueStatsDto`: `planFees`, `sportFees`, `total` y `byPlan`/`bySport` (`RevenueLineDto`: `id`, `name`, `count`, `unitFee`, `subtotal`; mayor subtotal primero). Ingreso mensual estimado = Σ `MonthlyTotal` de las afiliaciones activas con las cuotas vigentes hoy; no refleja pagos |
| `GET` | `/api/Memberships/stats/composition` | Admin | — | `200` `CompositionStatsDto`: `activeMembers`, `minorsWithoutAccount`, `byPlan` (`planId`, `name`, `kind`, `memberships`, `members`; más socios primero), `byGender` y `byAgeRange` (`{ key, count }`; edad real, franjas `0-10`…`50+` siempre en orden; `Unknown` si falta el dato) |
| `GET` | `/api/Memberships/stats/alerts` | Admin | — | `200` `AlertsDto`: `turningFifteen` (menores sin cuenta activos que cumplen 15 en los próximos 90 días o ya los cumplieron, con su titular; más urgentes primero) y `categoryMismatches` (inscripciones activas cuya categoría no admite la edad deportiva de `categoryYear` = año siguiente), cada lista con máximo 20 y su `…Total` |
| `GET` | `/api/Memberships/stats/trends?months=6` | Admin | — | `200` `TrendsDto`: `months` (`month` `yyyy-MM`, `newMembers`, `leftMembers`, `newMemberships`, `newEnrollments`; del más antiguo al actual, en curso; hasta 24, UTC), `averageMembershipApprovalHours`/`averageEnrollmentApprovalHours` (solicitud → aprobación de lo pedido por los socios, sin las altas de un Admin, en los últimos `approvalWindowDays` = 90 días; `null` si no hubo) |
| `GET` | `/api/Memberships?status=&pendingMembers=&search=&page=&pageSize=` | Admin | — | `200` `PagedResult<MembershipSummaryDto>` (más recientes primero) |
| `GET` / `POST` | `/api/Memberships/{id}`, `/api/Memberships` | Admin | alta en ventanilla: `{ email, planId }` (nace aprobada) | `200`/`201` `MembershipDto`, `404` o `409` |
| `POST` | `/api/Memberships/{id}/approve` · `/reject` · `/suspend` · `/reactivate` · `/cancel` | Admin | approve: `{ planId? }`; reject: `{ reason }` | `200` `MembershipDto`, `400` o `404` |
| `POST` / `DELETE` | `/api/Memberships/{id}/members/account` · `/minor` · `/{memberId}/approve` · `/{memberId}/reject` · `/{memberId}` | Admin | como en `me` | `200` `MembershipDto`, `400`, `404` o `409` |
| `POST` | `/api/Memberships/me/members/{memberId}/enrollments` | Bearer (titular o el propio socio) | `{ categoryId }` | `200` `MembershipDto` (inscripción pendiente), `400`, `403` o `404` |
| `DELETE` | `/api/Memberships/me/enrollments/{enrollmentId}` | Bearer (titular o el propio socio) | — | `200` (baja o retiro), `400`, `403` o `404` |
| `POST` | `/api/Memberships/{id}/members/{memberId}/enrollments` | Admin | `{ categoryId }` | `200` (nace activa), `400` o `404` |
| `POST` / `PUT` / `DELETE` | `/api/Memberships/{id}/enrollments/{enrollmentId}/approve` · `/reject` · `/category` · (baja) | Admin | reject: `{ reason }`; category: `{ categoryId }` | `200` `MembershipDto`, `400` o `404` |
| `GET` | `/api/Coaches/me` | Bearer | — | `200` `CoachDashboardDto`: `sports` (`sportId`, `sportName`, `activeCount`, `pendingCount`, `categories`: `categoryId`, `name`, `gender`, `minAge`, `maxAge`, `isActive`, `role`, `from`, `activeCount`, `pendingCount`) con las categorías vigentes del usuario; vacío si no entrena |
| `GET` | `/api/Coaches?sportId=&includeEnded=` | Admin | — | `200` `CoachAssignmentDto[]` (`id`, `memberId`, `userId`, `firstName`, `lastName`, `email`, `sportId`, `sportName`, `categoryId`, `categoryName`, `categoryGender`, `role`, `from`, `to`, `isCurrent`): vigentes y programadas (y terminadas con `includeEnded`) |
| `POST` | `/api/Coaches` | Admin | `AssignCoachRequest`: `email`, `categoryId`, `role` (`HeadCoach`/`Assistant`), `from?` (hoy por defecto) | `200` `CoachAssignmentDto`, `400`, `404` o `409` |
| `POST` | `/api/Coaches/{id}/end` | Admin | — | `204`, `400` (ya terminó) o `404` |
| `GET` | `/api/Enrollments?status=&sportId=&page=&pageSize=` | Admin | — | `200` `PagedResult<EnrollmentSummaryDto>` (más recientes primero) |
| `GET` | `/api/Enrollments/stats` | Admin | — | `200` `SportEnrollmentStatsDto[]` (`sportId`, `sportName`, `isActive`, `activeCount`, `pendingCount`, `categories`: `categoryId`, `name`, `gender`, `isActive`, `activeCount`, `pendingCount`): deportes activos (y los inactivos con inscripciones vivas) con sus categorías activas (y las inactivas con inscripciones); más inscriptos activos primero |
| `GET` | `/api/Enrollments/counts?sportId=` | Admin | — | `200` `CategoryEnrollmentCountDto[]` (`categoryId`, `activeCount`, `pendingCount`) |

`AuthTokensResponse`: `accessToken`, `accessTokenExpiresAt`, `refreshToken`, `refreshTokenExpiresAt`. `SportDto`: `id`, `name`, `isActive`, `currentFee` (`SportFeeDto` vigente o `null`), `categories` (`CategoryDto[]`: `id`, `name`, `gender`, `minAge`, `maxAge`, `isActive`). `PlanDto`: `id`, `name`, `kind`, `description`, `isPublic`, `isActive`, `currentFee`. `MembershipDto`: `id`, `status`, `plan` (`id`, `name`, `kind`), `currentFee`, `requestedAt`, `reviewedAt`, `rejectionReason`, `members` (`MemberDto[]`, titular primero: `id`, `userId?`, `memberNumber?`, `status`, `isHolder`, `firstName`, `lastName`, `email?`, `birthDate`, `gender`, `joinedAt`, `enrollments` (`EnrollmentDto[]`: `id`, `sportId`, `sportName`, `categoryId`, `categoryName`, `categoryGender`, `status`, fechas, `rejectionReason`)), `sportFees` (`EnrollmentFeeDto[]` de las inscripciones activas) y `monthlyTotal`. Los enums viajan como string (`JsonStringEnumConverter` global en `Program.cs`); `Gender` está en `ParqueSur.Shared.Enums` porque lo usarán varios módulos. Los errores se devuelven como `ProblemDetails` (mensaje en inglés en `detail`; en Sports y Members, además, `code`); sin token válido, los endpoints Bearer devuelven `401`.

- CORS: política `Frontend` con los orígenes de `Cors:AllowedOrigins` (en Development, `http://localhost:4200`).
- **Access token**: JWT Bearer (`Authorization: Bearer <accessToken>`) generado por `JwtTokenGenerator` (Application) con claims `sub` (Id del usuario), `email`, `jti` y un `role` por cada rol de Identity (se leen en login y refresh, así que un rol nuevo se ve tras el siguiente refresh). La API valida con `MapInboundClaims = false` y `RoleClaimType = "role"` (usar `[Authorize(Roles = Roles.Admin)]`, constantes en `Users.Contracts/Authorization/Roles.cs`); los controladores obtienen el Id con `User.TryGetUserId(...)` (`API/Extensions/ClaimsPrincipalExtensions.cs`) y lo pasan como `Guid`. Application y Persistence no conocen `HttpContext`.
- **Refresh token**: 64 bytes aleatorios en base64url; el frontend lo guarda y lo envía en el header `X-Refresh-Token`. En BD (`Users.RefreshTokens`) solo se guarda su SHA-256 en hex. Cada `/refresh` rota el token (revoca el usado y emite uno nuevo); presentar un token ya revocado revoca todos los del usuario. Cambiar la contraseña también los revoca todos.
- Configuración en la sección `Jwt`: `Key`, `Issuer`, `Audience`, `AccessTokenExpirationMinutes` (15), `RefreshTokenExpirationDays` (7). `Jwt:Key` (mín. 32 caracteres, validado al arrancar) va en **user-secrets**, igual que la connection string.
- **Roles**: `IdentitySeeder` (hosted service en Persistence) crea al arrancar los roles de `Roles.All` que falten; es idempotente y, si falla (BD caída), solo registra el error. No se siembra ninguna cuenta: los roles se asignan a mano con `sql/assign-roles.sql` (completar `@UserId` y la lista `@Roles`; valida que el usuario y los roles existan y es idempotente).

## Modelo del club

Cada módulo tiene su schema y la estructura de capas de Users. Entre módulos solo hay Ids (`Guid`), sin FK entre schemas; las validaciones cruzadas se hacen con interfaces de Contracts.

- **Sports** (implementado, ver "Módulo Sports"): deportes, categorías y aranceles (`SportFee`: monto que suma cada deporte a la cuota).
- **Members** — implementado (ver "Módulo Members"): planes, afiliaciones con aprobación, miembros (incluidos los menores de 15 sin cuenta) e inscripciones a deportes con aprobación. Sin descuentos familiares por ahora. **Pendiente** (etapas siguientes):
  - Aviso de los 15 años (hoy ya se listan en "Avisos" del panel): un proceso diario avisa al titular cuando un menor sin cuenta cumple 15 (en la app; por email cuando haya servicio) para que se registre y se vincule su `UserId` al `Member` existente (conservando número de socio e inscripciones).
  - Aviso de cambio de categoría por edad (hoy ya se listan en "Avisos" del panel para el año siguiente): al empezar el año, detectar inscripciones cuya categoría ya no corresponde a la edad deportiva del socio (hoy solo se valida al inscribir o cambiar de categoría).
  - Roles del club (todo el personal debe ser socio): `CoachAssignment` ya está implementado (ver "Módulo Members"); falta `ClubPosition` (`MemberId`, `President | Treasurer | …`, `From`/`To`). Son datos del dominio con historial, distintos de los roles de Identity (que son permisos).
- **Cuota** de una afiliación en un mes = plan vigente + Σ `SportFee` vigente por cada inscripción activa de cada miembro (ya implementado como `MonthlyTotal`). La facturación (cuotas generadas, pagos) irá en un módulo `Billing` posterior.

## Pendiente

Estado al 27/09/2026: módulos Users, Sports y Members (afiliaciones + inscripciones a deportes) implementados y probados de punta a punta (API y navegador). Pantalla de perfil (`/profile`) y panel de administración (`/admin`, seis secciones) implementados; los endpoints `…/stats*` del panel están probados con tests del frontend y contra la BD con SQL, pero aún no se revisaron en el navegador con una sesión de Admin real. Próximos pasos sugeridos, en orden:

### Modelo del club (siguientes etapas de Members)

1. **Roles del club**: `ClubPosition` (Presidente, Tesorero…), con historial `From`/`To`; todo el personal debe ser socio. Los entrenadores (`CoachAssignment`) ya están; posibles mejoras: listado de los socios de cada categoría para el entrenador, historial de asignaciones en la UI (`includeEnded`) y terminar las asignaciones automáticamente cuando el entrenador deja de ser socio.
2. **Aviso de los 15 años**: proceso diario (`BackgroundService`) que detecta menores sin cuenta que cumplen 15 y avisa al titular (en la app; por email cuando exista el servicio). Flujo para vincular la cuenta nueva del menor a su `Member` existente conservando número de socio e inscripciones. Necesita un sistema de notificaciones en la app (no existe todavía).
3. **Categorías por edad al cambiar de año**: detectar inscripciones cuya categoría ya no corresponde a la edad deportiva del socio y ofrecer al Admin el cambio (hoy solo se valida al inscribir o al cambiar de categoría).
4. **Facturación (`Billing`)**: generar las cuotas mensuales a partir de `MonthlyTotal` (plan + aranceles), pagos y deuda. Definir antes si hay descuentos familiares (hoy no).

### Usuarios y cuenta

- `Home` es un placeholder (podría mostrar el resumen de "Mi afiliación").
- Recuperación de contraseña (forgot/reset) y registro con confirmación por email: pendientes de tener servicio de envío de email (hoy tras registrarse se inicia sesión directamente).
- Cambio de email del usuario (es también el `UserName` de login) y borrado lógico desde la API.
- Estado inicial del usuario: se crea con `Status = None` (no se llama a `Activate()`); el login no comprueba `Status`.
- Sin lockout por intentos fallidos en el login ni limpieza de refresh tokens caducados/revocados.
- Gestión de roles desde la API (hoy solo con `sql/assign-roles.sql`).

### Técnico

- El backend no tiene tests automatizados (las reglas de dominio de Sports y Members se probaron con scripts `curl`); candidato: proyecto de tests del dominio de Members.
- Las vigencias (aranceles, cuotas) y edades usan la fecha UTC del servidor; revisar si hace falta la zona horaria de Argentina.

### Datos de prueba en la BD de desarrollo

Usuarios `sports-admin@` (rol Admin), `sports-user@`, `adulto2@`, `adulto3@`, `teen@` y `nuevo@parquesur.test` (todos con la misma contraseña de prueba), deportes "Hockey sobre césped" y "Básquet" con categorías y aranceles, planes Individual / Grupo familiar / Personal bonificado, y afiliaciones e inscripciones en distintos estados. Borrarlos cuando haga falta una base limpia.
