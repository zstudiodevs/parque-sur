# Entorno Docker (simulación de producción)

API y frontend compilados en Release, SQL Server con la base de "producción" y un login para los tests, y
observabilidad con OpenTelemetry → Elastic APM Server → Elasticsearch → Kibana.

| Servicio | Qué es | Acceso desde la máquina |
|---|---|---|
| `frontend` | Angular (build de producción) en nginx; reenvía `/api` a la API | http://localhost:8080 |
| `api` | ASP.NET Core en Release (`Production`), solo accesible a través de nginx | — |
| `migrator` | Aplica las migraciones de todos los módulos y termina | — |
| `mailpit` | Servidor de correo de prueba: recibe los emails de la API (recuperar contraseña, avisos) sin mandarlos | http://localhost:8025 |
| `sqlserver` | SQL Server 2025 Developer: base `ParqueSur` + bases de los tests | `localhost,14333` |
| `db-init` | Crea la base y los logins (`parquesur_app`, `parquesur_tests`) y termina | — |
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

Orden: `sqlserver` (healthy) → `db-init` → `migrator` → `api` → `frontend`. Un despliegue nuevo del código es el
mismo comando: reconstruye las imágenes, el migrador aplica lo pendiente y la API se reinicia. `docker compose down`
para todo; `down -v` además borra los datos (SQL Server y Elasticsearch).

## Primer Admin

Registrarse desde el frontend y asignar el rol con `sql/assign-roles.sql` (completar `@UserId`) contra la base del
contenedor, por ejemplo:

```bash
MSYS_NO_PATHCONV=1 docker compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "<MSSQL_SA_PASSWORD>" -C -d ParqueSur -b -i /dev/stdin < ../sql/assign-roles.sql
```

(`MSYS_NO_PATHCONV=1` solo hace falta en Git Bash de Windows, que si no convierte `/opt/...` en una ruta de Windows.)

El rol aparece en el token a partir del siguiente login.

## Emails

La API manda los emails por SMTP a `mailpit`, que los guarda sin enviarlos: se ven en http://localhost:8025 (por
ejemplo, el enlace de "¿Olvidaste tu contraseña?"). Los enlaces apuntan a `App__FrontendUrl`. Para un servidor real,
cambiar `Email__Smtp__Host`/`Port`/`EnableSsl` y agregar `Email__Smtp__User`/`Password` y `Email__From`.

## Tests contra este SQL Server

Los tests de persistencia y de la API crean y borran sus propias bases (`ParqueSur_Tests_<Nombre>`) con el login
`parquesur_tests` (rol `dbcreator`: no puede tocar la base de producción):

```bash
PARQUESUR_TEST_SQLSERVER="Server=localhost,14333;User Id=parquesur_tests;Password=<TESTS_DB_PASSWORD>;TrustServerCertificate=True" dotnet test --solution backend.slnx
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
