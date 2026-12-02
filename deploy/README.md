# Entorno Docker (simulación de producción)

API y frontend compilados en Release, PostgreSQL 17 (la versión de Supabase) con la base de "producción" y un rol
para los tests, y
observabilidad con OpenTelemetry → Elastic APM Server → Elasticsearch → Kibana.

| Servicio | Qué es | Acceso desde la máquina |
|---|---|---|
| `frontend` | Angular (build de producción) en nginx; reenvía `/api` a la API | http://localhost:8080 |
| `api` | ASP.NET Core en Release (`Production`), solo accesible a través de nginx | — |
| `migrator` | Aplica las migraciones de todos los módulos y termina | — |
| `mailpit` | Servidor de correo de prueba: recibe los emails de la API (recuperar contraseña, avisos) sin mandarlos | http://localhost:8025 |
| `postgres` | PostgreSQL 17: base `parquesur` + bases de los tests | `localhost:15432` |
| `db-init` | Crea (o actualiza) los roles `parquesur_app` y `parquesur_tests` y la base, y termina | — |

Para desarrollar no hace falta todo esto: `docker-compose.dev.yml` levanta solo un PostgreSQL en `localhost:5432` para
`dotnet run` y los tests (`docker compose -f deploy/docker-compose.dev.yml up -d`).
| `elasticsearch` / `kibana` / `apm-server` | Logs, trazas y métricas de la API | Kibana: http://localhost:5601 |

## Demo en un paso (`demo.ps1`)

Desde la raíz del repo, en PowerShell (o doble clic en `deploy\demo.cmd`, que no depende de la política de ejecución):

```powershell
.\deploy\demo.ps1                                    # build + contenedores + abre http://localhost:8080
.\deploy\demo.ps1 -AdminEmail admin@parquesur.test   # además deja a ese usuario como Admin (si no existe, lo registra)
.\deploy\demo.ps1 -SinBuild                          # sin reconstruir (sin internet: construir antes, con conexión)
.\deploy\demo.ps1 -ConObservabilidad                 # también Elasticsearch, Kibana y APM Server
.\deploy\demo.ps1 -Detener                           # detiene todo, conserva los datos
```

Arranca Docker Desktop si no está corriendo, crea `deploy/.env` con contraseñas al azar si no existe, construye las
imágenes, levanta los contenedores, espera a que la API responda a través de nginx y abre el navegador. Sin
`-ConObservabilidad` usa `docker-compose.sin-observabilidad.yml`, que saca a Elastic Stack (~2 GB de RAM) de las
dependencias de la API y apaga la exportación OTLP. El build necesita internet (imágenes base, NuGet y npm); levantar
con `-SinBuild` no, siempre que las imágenes ya estén en la máquina.

## Arranque

```bash
cd deploy
cp .env.example .env   # completar contraseñas y JWT_KEY
docker compose up -d --build
```

Orden: `postgres` (healthy) → `db-init` → `migrator` → `api` → `frontend`. Un despliegue nuevo del código es el
mismo comando: reconstruye las imágenes, el migrador aplica lo pendiente y la API se reinicia. `docker compose down`
para todo; `down -v` además borra los datos (PostgreSQL y Elasticsearch).

Si `.env` es de antes del paso a PostgreSQL, `demo.ps1` le agrega las claves que falten (`POSTGRES_PASSWORD`, …); a mano,
copiarlas de `.env.example`. El volumen viejo `parquesur_sqlserver-data` ya no se usa y se puede borrar
(`docker volume rm parquesur_sqlserver-data`).

## Primer Admin

Lo más simple: `.\deploy\demo.ps1 -AdminEmail …`. A mano: registrarse desde el frontend y asignar el rol con
`sql/assign-roles.sql` (completar `user_id`) contra la base del contenedor:

```bash
docker compose exec -T postgres psql -U postgres -d parquesur -v ON_ERROR_STOP=1 < ../sql/assign-roles.sql
```

El rol aparece en el token a partir del siguiente login.

## Emails

La API manda los emails por SMTP a `mailpit`, que los guarda sin enviarlos: se ven en http://localhost:8025 (por
ejemplo, el enlace de "¿Olvidaste tu contraseña?"). Los enlaces apuntan a `App__FrontendUrl`. Para un servidor real,
cambiar `Email__Smtp__Host`/`Port`/`EnableSsl` y agregar `Email__Smtp__User`/`Password` y `Email__From`.

Producción (Render) manda por la API HTTP de Brevo, porque Render bloquea SMTP. Para probarlo acá, en el servicio
`api`, agregar las variables `Email__Provider: Brevo` y `Email__ApiKey: <clave de la API de Brevo>`, y quitar las
de SMTP: con `Provider`, SMTP se ignora. `Email__From` tiene que ser un remitente verificado en Brevo.

## Tests contra este PostgreSQL

Los tests de persistencia y de la API crean y borran sus propias bases (`parquesur_tests_<nombre>`) con el rol
`parquesur_tests` (`CREATEDB`: no puede conectarse a la base de producción):

```bash
PARQUESUR_TEST_POSTGRES="Host=localhost;Port=15432;Username=parquesur_tests;Password=<TESTS_DB_PASSWORD>" dotnet test --solution backend.slnx
```

## Observabilidad

- Cada request tiene un **CorrelationId**: el del header `X-Correlation-Id` si el cliente manda uno válido o, si no,
  el TraceId de la traza. Se devuelve en el header de la respuesta y va en todos los logs del request junto con
  `ClientIp` y, si hay sesión, `UserId` (también como `user.id` en la traza).
- Kibana → **Observability → Applications (APM)** → `parquesur-api`: trazas por endpoint (con las consultas SQL) y sus
  logs. **Discover** sobre los data views `logs-*` / `traces-*`:
  - Logs: `labels.CorrelationId` (flujo completo de un request, del inicio al fin), `labels.UserId` (agrupar para ver
    los usuarios más activos), `labels.ClientIp`, `trace.id`. Los logins fallidos quedan con el email y la IP.
  - Trazas: `labels.correlation_id` y `labels.user_id`.
- Los comandos SQL de EF no se registran como logs en producción (`Microsoft.EntityFrameworkCore.Database.Command` en
  `Warning`): quedan como spans de la traza.
- Detrás de Docker Desktop, la IP del cliente que ve la API es la del gateway de Docker (`172.x.x.1`); en un host real
  sería la del navegador (nginx la pasa en `X-Forwarded-For`).
- Elasticsearch corre sin seguridad (sin usuarios ni TLS): es un entorno local, no una configuración de producción.
