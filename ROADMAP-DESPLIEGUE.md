# Roadmap de despliegue — Render + Supabase (piloto de hockey)

Plan para llevar Parque Sur a producción en **Render** (API y frontend) con **Supabase** (PostgreSQL) para el piloto
acotado a hockey. Reemplaza la opción "VPS con Docker + SQL Server Express" de la sección *Piloto de hockey →
Infraestructura* de `PENDING.md`; el resto de esa sección (decisiones del club, carga de datos, legal) sigue vigente.

Cómo usarlo: las fases van en orden y cada una tiene su **criterio de terminado**. Al cerrar una tarea, marcarla con
`[x]` y la fecha; al tomar una decisión, anotarla en "Decisiones". Redactado el 01/12/2026.

> Los límites de los planes gratuitos cambian seguido: lo que figura acá es lo conocido a fines de 2026 y hay que
> **confirmarlo en las páginas de precios de Render y Supabase en la Fase 0**.

---

## 1. Arquitectura objetivo

```
                 ┌───────────────────────────────┐
 navegador ────► │ Render · Static Site (gratis) │  app.<dominio>   Angular (dist/parque-sur/browser)
     │           └───────────────────────────────┘
     │  HTTPS + WebSocket (SignalR), CORS
     ▼
 ┌──────────────────────────────────────┐        ┌───────────────────────────────────────┐
 │ Render · Web Service (Docker)        │  SSL   │ Supabase · PostgreSQL                 │
 │ api.<dominio>  ParqueSur.API         │ ─────► │ pooler en modo sesión (IPv4, :5432)   │
 │ región Virginia (US East)            │        │ región us-east-1 (N. Virginia)        │
 │ jobs periódicos + SignalR + /health  │        │ un schema por módulo                  │
 └──────────────────────────────────────┘        └───────────────────────────────────────┘
        │ HTTPS                                           ▲
        ▼                                                 │ pg_dump nocturno
 proveedor de email (API HTTP)                   GitHub Actions → almacenamiento externo cifrado
```

- **Un solo servicio de API** (una instancia): los procesos periódicos y SignalR asumen una sola instancia.
- **Frontend y API en la misma cuenta de Render.** Los Static Sites son gratis y no tienen límite; **no hace falta
  (ni conviene) una segunda cuenta**: abrir cuentas para esquivar los límites del plan gratis va contra los términos
  de Render.
- **API y base en la misma región** (Render no tiene región en Sudamérica). Si la API queda en EE.UU. y la base en
  São Paulo, cada consulta suma más de 100 ms y una pantalla hace varias.
- **Infraestructura como código**: `render.yaml` (Blueprint) en el repo con los dos servicios; los secretos se cargan
  en el panel de Render (`sync: false`), nunca en el repo.

## 2. Restricciones de los planes gratuitos y cómo las resolvemos

| Servicio | Restricción | Impacto en Parque Sur | Respuesta |
|---|---|---|---|
| Render Web Service free | Se apaga tras ~15 min sin tráfico; arranca en ~1 min | Sin la API encendida no corren los procesos periódicos (recordatorios de partidos cada 15 min, aviso de cuota cada hora). Las cuotas del mes se recuperan al arrancar. El primer usuario espera un minuto. | **Recomendado: plan Starter (~US$7/mes)**. Si no: ping externo a `/health` cada 10 min (cron-job.org/UptimeRobot) y pantalla de espera en el frontend (Fase 4). |
| Render Web Service free | 750 h/mes por cuenta | Alcanza para **un** servicio encendido todo el mes (744 h). | Un solo servicio de API. |
| Render Web Service free | SMTP saliente bloqueado (25/465/587) | No salen los emails de avisos ni el de recuperar la contraseña. | Transporte de email por **API HTTP** (Fase 3). Sirve igual en el plan pago. |
| Render Web Service free | 512 MB de RAM, CPU compartida | Alcanza para el tráfico de una disciplina. | GC de estación de trabajo y sin exportar telemetría (Fase 3). |
| Render (cualquier plan) | Disco efímero; cada despliegue reinicia la instancia | Se pierden los `.eml`/`.txt` de `PickupDirectory` y lo encolado en memoria (emails, WhatsApp). | Nada en disco; la outbox durable queda para después del piloto (ver "Riesgos"). |
| Render free | Sin *pre-deploy command* | El `ParqueSur.Migrator` no tiene dónde correr. | Migrar al arrancar la API con una opción (Fase 3). |
| Supabase free | 500 MB de base, 2 proyectos | Sobra para el piloto. | Revisar el tamaño en la Fase 7. |
| Supabase free | Se pausa tras 7 días sin actividad | Con la API consultando cada 15 min no debería pasar. | Monitorear; con el plan gratis de Render sin ping, podría pausarse. |
| Supabase free | **Sin copias de seguridad descargables** | Hay pagos y datos de menores: perder la base no es aceptable. | `pg_dump` nocturno propio, cifrado y fuera de Supabase, con restauración probada (Fase 5). |
| Supabase | La conexión directa es solo IPv6; Render no sale por IPv6 | La API no podría conectarse directo. | Usar el **pooler (Supavisor) en modo sesión**, puerto 5432 (IPv4). No usar el modo transacción (6543): rompe los prepared statements de Npgsql. |
| Supabase | Expone una Data API (PostgREST) | Nuestras tablas están en schemas propios, no en `public`, pero conviene cerrar la puerta. | Desactivar la Data API del proyecto (Fase 6). |

## 3. Decisiones

Recomendación propuesta; marcar la que se tome.

- [x] **Plan de la API** (02/12/2026: **Free**, con ping externo a `/health` y la pantalla de espera del frontend;
      se pasa a Starter desde el panel si hace falta): Starter (~US$7/mes, sin apagarse) o free con ping externo.
- [ ] **Base**: Supabase **(propuesto por infraestructura)** o Neon (equivalente: solo Postgres, conexión IPv4
      directa). El plan está escrito para Supabase; con Neon cambian solo la Fase 6 y la cadena de conexión.
- [ ] **Abandonar SQL Server por completo** **(recomendado)**: un solo motor en desarrollo, tests, `deploy/` y
      producción. Mantener los dos proveedores duplica las migraciones y los tests.
- [x] **Proveedor de email** (02/12/2026: **Brevo**, implementado en la Fase 3): Brevo (gratis, ~300 emails/día) **(recomendado)** o Resend (gratis, 100/día y
      3.000/mes). El aviso de cuota sale el día 1 a todos los titulares a la vez: con más de 100 titulares, Resend
      gratis no alcanza ese día.
- [ ] **Dominio del club** (p. ej. `app.parquesur.com.ar` y `api.parquesur.com.ar`): hace falta para el email
      (SPF/DKIM) y es lo deseable para los enlaces. Sin dominio se puede arrancar con `*.onrender.com`, pero el email
      tendría mala entregabilidad.
- [x] **Dónde guardar los backups** (02/12/2026: **artifacts de GitHub Actions**, 30 días, cifrados con `age`; sin
      otra cuenta): Cloudflare R2 o Backblaze B2 (capa gratis), una carpeta de Google Drive del club o artifacts de
      GitHub. Siempre cifrados (datos de menores).
- [ ] **Usuario de la base**: el `postgres` del proyecto para el piloto **(recomendado, más simple)** o un rol propio
      con permisos solo sobre los schemas de la app.

---

## 4. Fases

| Fase | Contenido | Estimación |
|---|---|---|
| 0 | Preparación y decisiones | trámites (club) |
| 1 | Backend en PostgreSQL (código y tests) | 2–3 días |
| 2 | Entorno local, `deploy/` y scripts en PostgreSQL | ½ día |
| 3 | Adaptar la API a Render | 1–1½ días |
| 4 | Frontend como sitio estático | ½–1 día |
| 5 | CI, despliegue automático y backups | 1 día |
| 6 | Crear la infraestructura y primer despliegue | ½ día |
| 7 | Endurecer y validar antes de abrir | 1–2 días |
| 8 | Puesta en marcha del piloto | según el club |

Las fases 1–5 se desarrollan y prueban en local; recién la 6 crea cosas en Render y Supabase. La 4 se puede hacer en
paralelo con la 1–3.

### Fase 0 — Preparación y decisiones

- [ ] Tomar las decisiones de la sección 3.
- [ ] Confirmar en las páginas de precios los límites de la sección 2 (Render free/Starter, Supabase free, proveedor
      de email).
- [ ] Crear las cuentas a nombre del club (o con un email del club), con 2FA: Render, Supabase, proveedor de email y
      almacenamiento de backups. Que no dependan de una cuenta personal.
      **Por ahora** (acordado con el club, 03/12/2026): Render, Supabase y Brevo corren en las cuentas del estudio
      ZStudio, que desarrolla la app. Pasarlas a cuentas del club si el piloto se extiende.
- [ ] Dominio: quién lo administra y acceso a su DNS.
- [ ] Gestor de contraseñas compartido para los secretos de producción (no por chat ni email).

**Terminado cuando**: las decisiones están anotadas y existen las cuentas.

### Fase 1 — Backend en PostgreSQL

Es la fase más grande. El objetivo es que **los 1343 tests del backend pasen contra PostgreSQL**.

> **Hecha el 02/12/2026** (rama `feature/postgresql`): los 1343 tests + 10 nuevos pasan contra `postgres:17`. Cambios
> respecto de lo planeado: los nombres únicos usan **`citext`** (extensión "trusted", disponible en Supabase) en lugar
> de una collation ICU no determinística; es más simple y la comparación de los repositorios también deja de
> distinguir mayúsculas. `ResetAsync` siguió con `DELETE` en orden (con tablas chicas es más rápido que `TRUNCATE`).
> Npgsql 10.0.4 exige EF Core 10.0.15 (todos los paquetes de EF subieron de 10.0.12). Las consultas no pueden
> proyectar a tuplas (Npgsql las traduce a `ROW(...)`). Queda abierto el orden alfabético (ver 1.4).

**1.1 Proveedor**
- [x] Cambiar `Microsoft.EntityFrameworkCore.SqlServer` por `Npgsql.EntityFrameworkCore.PostgreSQL` (versión 10.x)
      en los 6 proyectos de Persistence, `ParqueSur.API`, `ParqueSur.Migrator` y `ParqueSur.Testing`.
- [x] `UseSqlServer(...)` → `UseNpgsql(...)` en los 6 `DependencyInjection.cs`, conservando
      `MigrationsHistoryTable("__EFMigrationsHistory", Schema)` y el interceptor de auditoría.
- [x] Mantener los nombres en PascalCase (sin convención snake_case): menos cambios y el SQL a mano sigue siendo
      reconocible. En PostgreSQL hay que escribirlos entre comillas dobles (`"Members"."Members"`).
- [x] Reintentos ante fallos transitorios (`EnableRetryOnFailure`): la base está en otra red. No hay
      `BeginTransaction` explícitos en los repositorios, así que no hace falta envolver nada con
      `CreateExecutionStrategy`; revisarlo si aparece alguno.

**1.2 Migraciones**
- [x] Borrar las 14 migraciones de SQL Server (y sus snapshots) y generar una `InitialCreate` por `DbContext` (6).
      El piloto arranca con la base vacía, así que no hay datos que conservar.
- [x] Revisar las migraciones generadas: tipos (`varchar(n)`, `timestamp with time zone`, `date`, `time`,
      `numeric(18,2)`), schemas, índices y la secuencia.

**1.3 SQL propio de SQL Server**
- [x] **Índices filtrados** → índices parciales, con comillas dobles en lugar de corchetes (6):
  - `Billing` `BillingEntityTypeConfigurations.cs:67`: `"Status" <> 'Voided'`.
  - `Members` `CoachAssignmentEntityTypeConfiguration.cs:41`: `"To" IS NULL`.
  - `Members` `MemberEntityTypeConfiguration.cs:53` y `:56`: miembros vivos y `"MemberNumber" IS NOT NULL`.
  - `Members` `SportEnrollmentEntityTypeConfiguration.cs:49`: inscripciones vivas.
  - `Notifications` `NotificationEntityTypeConfiguration.cs:51`: `"ReadAt" IS NULL`.
- [x] **Secuencia del número de socio**: `NEXT VALUE FOR` (`MembershipsRepository.cs:23`) →
      `SELECT nextval('"Members"."MemberNumbers"') AS "Value"`. Actualizar el comentario de la línea ~611 (el límite
      de las subconsultas era de SQL Server).
- [x] **Violaciones de unicidad**: `SqlException` con los números 2601/2627 → `PostgresException` con
      `SqlState == PostgresErrorCodes.UniqueViolation` (`23505`) en `BillingRepository.cs`, `SportsRepository.cs` y
      `Members/.../Extensions/DbContextExtensions.cs`. Son los respaldos de reglas como "una sola afiliación viva".
- [x] `ParqueSur.Migrator/Program.cs`: reintentar ante `NpgsqlException` en lugar de `SqlException`.

**1.4 Diferencias de comportamiento (lo más fácil de pasar por alto)**
- [x] **Mayúsculas y minúsculas.** SQL Server compara sin distinguirlas; PostgreSQL sí las distingue.
  - *Unicidad de nombres*: `SportsRepository.cs:159` (`s.Name == name`) y `PlansRepository.cs:117` dejarían crear
    "Hockey" y "hockey", y los índices únicos de `Sport.Name`, `MembershipPlan.Name` y
    `Category (SportId, Name, Gender)` también. ~~Solución: una *collation* ICU no determinística~~ Hecho con
    columnas `citext` (`IsCaseInsensitive()` de `Shared.Infrastructure`).
  - *Búsquedas*: `UserDirectory.cs:44` (`Contains` sobre nombre, apellido y email; la usan deudores y afiliaciones)
    → `EF.Functions.ILike(..., $"%{texto}%")`, escapando `%` y `_`. Antes de PostgreSQL 18, `LIKE` no funciona con
    collations no determinísticas, por eso acá se usa `ILike` y no la collation.
  - Identity no se ve afectado: busca por `NormalizedEmail`/`NormalizedUserName`.
- [x] **Fechas.** Npgsql rechaza un `DateTime` que no esté marcado como UTC al escribirlo en
      `timestamp with time zone`. La app ya trabaja en UTC (`ClubClock`), pero los tests van a mostrar si queda algún
      `DateTime` sin marcar (p. ej. armado con `new DateTime(...)` o `ToDateTime(...)`). Los value converters que
      "leen como UTC" se pueden quitar o dejar: Npgsql ya devuelve `Kind = Utc`.
- [ ] **Orden alfabético** (24 `OrderBy`/`ThenBy` por nombre): verificar que "Álvarez" y "Ñañez" queden bien
      ordenados con la collation de la base de Supabase; si no, collation ICU `es-AR-x-icu` en esas columnas.
      En el `postgres:17` local (`en_US.utf8`) las tildes se ordenan bien, pero la Ñ va junto con la N ("Ñañez" antes
      que "Nuñez"). Detalle menor: revisarlo en la Fase 6, con la base de Supabase.
      **03/12/2026, base de Supabase**: PostgreSQL 17.12 con `en_US.UTF-8`, mismo resultado ("Ñañez" antes que
      "Nava"). La collation `es-x-icu` (y `es-AR-x-icu`) está disponible y ordena bien
      (`Nava < Nuñez < Ñañez < Ortiz`): ponerla en las columnas de nombres (`UseCollation`, con migración) o en los
      `OrderBy` (`EF.Functions.Collate`).
- [x] **SQL a mano con alias `[Value]`** (`SqlQueryRaw`): pasar a `"Value"`.

**1.5 Tests**
- [x] `ParqueSur.Testing/DatabaseFixture`: conexión a un PostgreSQL local (variable de entorno
      `PARQUESUR_TEST_POSTGRES`, por defecto `Host=localhost;Port=5432;Username=postgres;Password=…`), crear y borrar
      `parquesur_tests_<módulo>` (`DROP DATABASE … WITH (FORCE)`).
- [x] ~~`ResetAsync`: `TRUNCATE "Schema"."Tabla", … CASCADE` en una sola sentencia~~ Se quedó con `DELETE FROM` en
      orden (más rápido con tablas chicas). Las secuencias siguen sin reiniciarse.
- [x] `GetTableSchemas`: `information_schema.tables` sin los schemas del sistema (`pg_catalog`,
      `information_schema`, `public`).
- [x] `MembersInfrastructureTests.MemberNumberSequence_ExistsInModuleSchema`: `sys.sequences` →
      `information_schema.sequences`.
- [x] `ApiTest` (`ExecuteSqlInterpolatedAsync` para dar el rol Admin), `ApiInfrastructureTests` y cualquier otro SQL
      de los tests: sintaxis de PostgreSQL.
- [x] Tests nuevos para lo que cambia de comportamiento: crear "hockey" con "Hockey" existente → 409; buscar "garcía"
      encuentra "García".
- [x] Actualizar la sección "Tests del backend" de `CLAUDE.md`.

**Terminado cuando**: `dotnet test --solution backend.slnx` pasa completo contra PostgreSQL, sin referencias a
`SqlServer`/`SqlClient` en el código (`grep -ri "sqlserver\|sqlclient" backend` solo en documentación histórica).

### Fase 2 — Entorno local, `deploy/` y scripts en PostgreSQL

- [x] Desarrollo: PostgreSQL 17 (la versión de Supabase) en Docker
      (`docker compose -f deploy/docker-compose.dev.yml up -d`, en `127.0.0.1:5432`) y la connection string en
      los user-secrets de `ParqueSur.API`. Los datos de prueba de la base de desarrollo actual se pierden; volver a
      crearlos con el flujo normal o con un script de semilla.
- [x] `deploy/docker-compose.yml`: el servicio `sqlserver` y `db-init` pasan a `postgres:17` con su script de
      inicio (`deploy/postgres/init.sql`, que ejecuta `db-init` con `psql` en cada arranque, idempotente: base
      `parquesur`, rol de la app y rol de tests). Actualizar `.env.example`,
      `demo.ps1` y `deploy/README.md`.
- [x] `sql/assign-roles.sql` → versión PostgreSQL (mismo comportamiento: valida usuario y roles, idempotente).
      Es como se crea el primer Admin en producción.
- [x] `CLAUDE.md`: "Configuración", "Tests del backend", "Despliegue en Docker" y las notas de SQL Server.

**Terminado cuando**: `deploy/demo.ps1` levanta todo con PostgreSQL y la app funciona en `http://localhost:8080`.

### Fase 3 — Adaptar la API a Render

> **Hecha el 02/12/2026** (rama `feature/render-api`), salvo el email real: falta la cuenta de Brevo del club
> (Fase 0). La imagen construida sin `--target` arrancó contra una base vacía:
> - migró los 6 módulos, creó los roles y respondió `/health`;
> - en recuperar la contraseña hizo 3 intentos contra `api.brevo.com` (401 con una clave falsa), sin la clave en los
>   logs;
> - usó ~85 MB de memoria recién arrancada.
>
> Además se apagó el cifrado GSS de Npgsql (`GSS Encryption Mode=Disable`): sin eso, cada conexión nueva intentaba
> Kerberos y dejaba "Cannot load library libgssapi_krb5" en la consola.

- [x] **Dockerfile**: `api` pasó a ser la última etapa (Render construye la última si no se le indica otra). Queda
      verificar en la Fase 6 que Render acepte el `RUN --mount=type=cache` (BuildKit); si no, quitarlo.
- [x] **Migrar al arrancar**: opción `Database:MigrateOnStartup` (falso por defecto; verdadero en Render).
  - Aplica las migraciones de los `DbContext` registrados antes de atender pedidos y de arrancar los procesos en
    segundo plano.
  - La lógica está en `DatabaseMigrator` (Shared.Infrastructure) y la comparten el Migrator y los tests.
  - Si falla, la API no arranca y Render mantiene la versión anterior.
  - En una base vacía EF registra como `fail` la consulta al historial de cada módulo, que todavía no existe: es
    normal.
- [x] **Email por API HTTP**: `BrevoEmailTransport`, con `Email:Provider=Brevo` y `Email:ApiKey`.
  - Usa los mismos reintentos del `EmailDispatcher`.
  - Sin la clave o con otro proveedor, la API no arranca.
  - Tests con un `HttpMessageHandler` falso.
  - SMTP y `PickupDirectory` siguen para desarrollo y `deploy/`.
- [x] **Puerto**: la imagen escucha en 8080 (`ASPNETCORE_HTTP_PORTS`); en Render, variable `PORT=8080`.
- [x] **Health check** de Render en `/health` (ya existía, anónimo y sin logs).
- [x] **Memoria**: `DOTNET_gcServer=0` en la imagen. Revisar el consumo con uso real en la Fase 7.
- [x] **Logs**: consola en JSON con `appsettings.Production.json` (Render y `deploy/`). OpenTelemetry sigue apagado
      sin `OTEL_EXPORTER_OTLP_ENDPOINT`.
- [x] **DataProtection**: al arrancar salen dos avisos (claves en un directorio del contenedor y sin cifrar). No lo
      usamos (JWT y tokens propios), así que son solo avisos. También avisa que no sabe el puerto HTTPS para
      redirigir: detrás del proxy de Render llega `X-Forwarded-Proto: https`, así que no redirige.
- [x] **Despliegues con dos instancias a la vez**: anotado en "Riesgos".

**Terminado cuando**: la imagen de la API arranca contra una base PostgreSQL vacía, la migra sola, responde `/health`
y manda un email real de prueba (recuperar la contraseña) por el proveedor HTTP. **Pendiente**: el email real, con la
clave de Brevo del club.

### Fase 4 — Frontend como sitio estático

> **Hecha el 02/12/2026** (rama `feature/static-frontend`). El build `render`, servido por un nginx sin proxy con la
> configuración de `render.yaml` (otro origen que la API, como en Render), funcionó contra la API local:
> - una ruta profunda carga la SPA;
> - el login pasa por CORS;
> - la notificación de la afiliación aprobada llegó en tiempo real por el WebSocket.

- [x] Configuración de build `render` con `environment.render.ts` (`fileReplacements`).
  - `apiUrl`/`hubUrl` absolutos: hoy `https://parquesur-api.onrender.com`, la URL de Render del servicio
    `parquesur-api`. Cambiarla en la Fase 6.
  - `environment.ts` sigue con `/api` para el nginx de `deploy/`.
  - El cliente de SignalR ya usa `withCredentials: false`, así que funciona entre dominios distintos.
- [x] Render Static Site en **`render.yaml`** (servicio `parquesur-app`):
  - build `npm ci && npm run build -- --configuration render` en `frontend/`;
  - publica `dist/parque-sur/browser`;
  - Node fijado en `frontend/.node-version` (24; Angular 22 pide `^22.22.3 || ^24.15.0 || >=26`).
- [x] Reescritura `/*` → `/index.html` (rutas de la SPA).
- [x] Encabezados:
  - `/*` → `no-cache`; `*.js`/`*.css` (todos con hash) → `public, max-age=31536000, immutable`;
  - de seguridad: `X-Content-Type-Options`, `Referrer-Policy` y `X-Frame-Options`, también en `frontend/nginx.conf`.
  - De paso se corrigió la regex de caché de `nginx.conf`, que no cubría los hash con `_` o `-`.
  - CSP queda para la Fase 7.
- [x] "Conectando con el servidor…" en `index.html`, dentro de `<app-root>`: lo reemplaza Angular al arrancar.
  - Aparece a los 1,5 s, solo con CSS, mientras `restoreSession` espera a la API.
  - Probado con un servidor que no responde.
  - Sin sesión guardada no se espera a la API: la demora se ve en el botón de login.

**Terminado cuando**: el build `render` pasa los tests y, servido en local contra la API de la Fase 3, se puede
iniciar sesión y recibir una notificación en tiempo real.

### Fase 5 — CI, despliegue automático y backups

> **Hecha el 02/12/2026** (rama `feature/ci-backups`), salvo ver el CI y el backup corriendo en GitHub y el
> despliegue real (Fase 6). Backup y restauración probados en local contra la base de desarrollo:
> - el `.dump.age` no se puede leer sin la clave;
> - la base restaurada tiene las mismas filas y la secuencia de socios;
> - la API arranca sobre ella sin migraciones pendientes y un usuario restaurado inicia sesión.
>
> actionlint no marca errores en los workflows.

- [x] **CI (GitHub Actions)**: `.github/workflows/ci.yml`, en cada push y PR, con tres jobs:
  - backend: tests contra un servicio `postgres:17`;
  - frontend: tests y build `render`;
  - imagen de la API sin `--target`, como Render, con BuildKit.
- [x] **Despliegue**: `branch: main` + `autoDeployTrigger: checksPass` en los dos servicios de `render.yaml`. Render
      despliega solo cuando los checks de GitHub del commit pasaron.
- [x] **`render.yaml`** (Blueprint):
  - web service `parquesur-api`: Docker, Virginia, plan free, `/health`, `buildFilter: backend/**`;
  - static site;
  - las variables de la tabla de la Fase 6, con los secretos y lo que depende del dominio en `sync: false`.
- [x] **Backup nocturno**: `.github/workflows/backup.yml`, a las 06:00 UTC y a mano con "Run workflow".
  - Corre `deploy/backup/backup.sh` en la imagen `postgres:17`: `pg_dump` de los 6 schemas, cifrado con `age` en un
    pipe.
  - Lo sube como artifact por 30 días.
  - Sin el secreto `BACKUP_DATABASE_URL` o la variable `BACKUP_AGE_RECIPIENT` falla (hasta el 09/12/2026 terminaba
    en verde con un aviso, y así pasaron sin backup del 04/12 al 08/12: la clave pública se había cargado como
    secreto en vez de variable).
  - Si falla, GitHub avisa por email.
- [x] **Procedimiento de restauración**: `deploy/backup/restore.sh` (crea `citext`, descifra y `pg_restore`) y la
      sección "Backups y restauración" de `deploy/README.md`.

**Terminado cuando**: un push a `main` con los tests en verde termina desplegado, y existe al menos un backup
restaurado con éxito en una base local.

### Fase 6 — Crear la infraestructura y primer despliegue

> **Estado al 03/12/2026**: desplegado sin dominio propio en https://parquesur-app.onrender.com (frontend) y
> https://parquesur-api.onrender.com (API), con la base en el proyecto Supabase "ParqueSurDemo" (pooler en modo
> sesión, `us-east-1`). Probado con un Admin y por la comisión del club. Faltan: cambiar la contraseña de la base,
> los backups en GitHub, el dominio, el monitoreo y la verificación del dominio en Brevo.

- [x] **Supabase**: proyecto en `us-east-1`, SSL obligatorio, cadena del pooler en modo sesión. Pendiente: cambiar la
      contraseña (se compartió por chat) y desactivar la Data API.
- [x] **Render**: aplicar el `render.yaml` (New → Blueprint), cargar las variables `sync: false` (tabla de abajo) y
      desplegar. Revisar que el auto-deploy quede en "After CI Checks Pass" y que acepte el
      `RUN --mount=type=cache` del Dockerfile.
- [x] **Backups**: par de claves de `age` generado de nuevo el 08/12/2026 (el del 03/12 no se guardó), secreto
      `BACKUP_DATABASE_URL` y variable `BACKUP_AGE_RECIPIENT` cargados; primer backup el 08/12/2026, restaurado
      completo en un PostgreSQL 17 vacío el 09/12/2026 (6 schemas, 20 usuarios, 15 afiliaciones).
  - Falta: guardar la clave privada en el gestor de contraseñas compartido (Fase 0, todavía no existe).
- [ ] **Dominio**: `api.<dominio>` → web service y `app.<dominio>` → static site (CNAME; Render emite los
      certificados). Actualizar `App__FrontendUrl` y `Cors__AllowedOrigins__0`.
  - Actualizar también `frontend/src/environment/environment.render.ts`, que apunta a
    `parquesur-api.onrender.com`.
  - Sin dominio: confirmar que Render le dio a la API esa URL. Si el nombre estaba tomado, le agrega un sufijo.
- [x] **Encabezados del sitio**: comprobado con `curl -I` (03/12/2026). `index.html` y las rutas llegan con
      `no-cache`. `main-*.js` y `styles-*.css` llegan con `immutable`, pero algunos `chunk-*.js` llegan con `no-cache`:
      las dos reglas coinciden y Render no siempre aplica la misma. No es un error (se revalidan con un 304); las
      reglas con glob de Render no permiten separarlos sin arriesgar el `index.html`.
- [ ] **Email**: verificar el dominio en el proveedor (SPF, DKIM y DMARC en el DNS).
- [ ] **Monitoreo**: UptimeRobot (o similar) sobre `https://api.<dominio>/health` con aviso por email. En el plan
      gratis también hace de ping para que no se apague.
- [x] Crear la primera cuenta y darle el rol Admin con `sql/assign-roles.sql` (versión PostgreSQL) desde el editor
      SQL de Supabase.

**Variables de entorno de la API**

| Variable | Valor |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `PORT` | `8080` |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` |
| `ConnectionStrings__DefaultConnection` | `Host=<pooler>.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<ref>;Password=…;SSL Mode=Require;Maximum Pool Size=10` (secreto) |
| `Database__MigrateOnStartup` | `true` |
| `Jwt__Key` | nueva, ≥ 32 caracteres (secreto) |
| `Cors__AllowedOrigins__0` | `https://app.<dominio>` |
| `App__FrontendUrl` | `https://app.<dominio>` |
| `Email__From` | `Parque Sur <avisos@<dominio>>` |
| `Email__Provider` / `Email__ApiKey` | `Brevo` / clave de la API de Brevo (secreto) |
| `Notifications__EmailEnabled` | `true` |
| `Notifications__WhatsAppEnabled` | `false` (hasta tener Meta) |
| `Jobs__Enabled` | `true` |
| `DOTNET_gcServer` | `0` |

`Club__TimeZone` y la sección `Jwt` (issuer, audience, vencimientos) quedan con los valores por defecto.

**Terminado cuando**: `https://app.<dominio>` abre, permite registrarse e iniciar sesión, y el Admin ve el panel.

### Fase 7 — Endurecer y validar antes de abrir

Con la app en internet, estos pendientes de `PENDING.md` pasan a ser **requisito**:

- [ ] **Rate limiting** en `login`, `register` y `forgot-password` (`Microsoft.AspNetCore.RateLimiting`, por IP; con
      los encabezados reenviados la IP es la real) y **lockout** por intentos fallidos.
- [ ] Limpieza periódica de refresh tokens vencidos o revocados (un `IRecurringJob` más).
- [ ] HSTS en la API (Render ya fuerza HTTPS).
- [ ] **Prueba de punta a punta en producción** con cuentas de prueba (que se borran después): registro, afiliación,
      inscripción a hockey, aprobación, entrenador con plantel, partido con citación y respuesta, notificación en
      tiempo real, email recibido (y que no caiga en spam), generar cuota y registrar pago.
- [ ] Probar la **restauración** del último backup (Fase 5) contra una base nueva.
- [ ] Revisar el consumo: memoria de la API en Render, tamaño de la base y conexiones en Supabase.
- [ ] Borrar los datos de la prueba y dejar la base limpia.

**Terminado cuando**: la prueba de punta a punta pasa y hay un backup restaurado de la base de producción.

### Fase 8 — Puesta en marcha del piloto

Lo detalla `PENDING.md` (*Piloto de hockey*: decisiones del club, datos, legal y comunicación). Resumen del orden:

- [ ] Carga inicial: deporte Hockey con categorías y aranceles reales, planes y cuotas.
- [ ] Admins definitivos y entrenadores asignados.
- [x] Política de privacidad y términos visibles en el registro (hay datos de menores): página pública `/privacy`
      y casilla obligatoria en el registro, con la fecha guardada (03/12/2026). Falta que el club revise el texto.
- [ ] Alta de los socios (registro propio o importación) y, si se cobra desde la app, el mes desde el que se generan
      cuotas.
- [ ] Guía corta para socios, entrenadores y Admins, y canal para reportar problemas.

---

## 5. Riesgos

| Riesgo | Mitigación |
|---|---|
| Una diferencia de comportamiento de PostgreSQL que los tests no cubren (mayúsculas, orden, fechas) | Fase 1.4 explícita, tests nuevos de esos casos y la prueba de punta a punta de la Fase 7. |
| Perder datos (Supabase free no da backups) | Backup nocturno propio, cifrado y probado (Fases 5 y 7). |
| Los backups viven en GitHub (artifacts del repo, 30 días) | Cifrados con `age` (la clave privada fuera de GitHub). Si se pierde el acceso al repo se pierden también los backups: bajar uno al mes a un lugar del club, o pasar a R2/B2 cambiando solo el último paso del workflow. |
| Avisos perdidos al reiniciar (cola en memoria) | Aceptado para el piloto. La outbox durable (`PENDING.md`, "Técnico") es lo siguiente si los avisos de cuota se vuelven críticos. |
| La API gratis se apaga y no corren los procesos periódicos | Plan Starter, o ping externo + monitoreo. |
| Durante un despliegue conviven unos segundos la versión vieja y la nueva, y los procesos periódicos pueden correr en las dos | `MonthlyChargesJob` está protegido (`Billing.Periods`). `DuesRemindersJob` y `MatchRemindersJob` marcan después de publicar: en el peor caso sale un aviso duplicado. Aceptado para el piloto. |
| Un cambio en los planes gratuitos de Render o Supabase | Todo es estándar (Docker y PostgreSQL): mudarse a otro proveedor (Railway, Fly.io, Neon, un VPS) es cambiar configuración, no código. |
| Datos de menores en servidores de EE.UU. | Mencionarlo en la política de privacidad (transferencia internacional, Ley 25.326) y consultarlo con el club. |
| Credenciales en manos de una sola persona | Cuentas del club con 2FA y gestor de contraseñas compartido (Fase 0). |

## 6. Costos

| Escenario | Render | Supabase | Email | Total aprox. |
|---|---|---|---|---|
| Todo gratis | API free + static site | free | free | **US$0** + dominio, con las limitaciones de la sección 2 |
| **Recomendado para el piloto** | API Starter + static site | free | free | **~US$7/mes** + dominio |
| Crecimiento (todo el club) | Starter o Standard | Pro (backups diarios, sin pausa) | plan pago si se superan los límites | ~US$32/mes o más |
