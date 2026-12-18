# Handoff — retomar Parque Sur desde la cuenta de Claude Code del estudio

Redactado el **12/12/2026**. Hasta acá el proyecto se desarrolló con Claude Code desde la **cuenta personal** del
desarrollador; desde ahora sigue en la **cuenta del estudio ZStudio**. La memoria de Claude (los apuntes que guarda
entre sesiones) es de cada cuenta y **no pasa sola** a la otra. Esta carpeta la reemplaza: tiene todo lo que Claude
sabía del proyecto, las decisiones tomadas y por qué, y lo que sigue.

## Qué leer y en qué orden

| # | Documento | Para qué |
|---|---|---|
| — | [`CLAUDE.md`](../../CLAUDE.md) | Referencia técnica completa: arquitectura, módulos, API, frontend, comandos, convenciones. Claude Code lo carga solo en cada sesión. |
| 1 | [01-contexto-y-estado.md](01-contexto-y-estado.md) | Qué es el proyecto, para quién, cronología, qué está en producción, ramas, cuentas y datos de prueba. |
| 2 | [02-decisiones.md](02-decisiones.md) | Registro de decisiones (producto, arquitectura, infraestructura, proceso) con fecha y motivo. |
| 3 | [03-como-trabajar.md](03-como-trabajar.md) | Cómo se trabaja en este repo: flujo de ramas y despliegue, cómo levantar todo, trampas de esta máquina, cómo verificar. |
| 4 | [04-proximos-pasos.md](04-proximos-pasos.md) | Lo pendiente, en orden, empezando por lo que hay que resolver ya. |
| 5 | [05-memoria-de-claude.md](05-memoria-de-claude.md) | La memoria de la cuenta personal, entrada por entrada, y cómo recrearla en la cuenta nueva. |
| — | [`PENDING.md`](../../PENDING.md) | El plan vivo de lo que falta (se marca con `[x]` y fecha al terminar). |
| — | [`ROADMAP-DESPLIEGUE.md`](../../ROADMAP-DESPLIEGUE.md) | El plan por fases del piloto en Render + Supabase, con decisiones, riesgos y costos. |

`ROADMAP.md` es **histórico** (septiembre de 2026): todo lo que lista está hecho. El plan vigente es `PENDING.md`.

## Arranque en la cuenta nueva (checklist)

1. **Repositorio**: `https://github.com/zstudiodevs/parque-sur` (organización `zstudiodevs`). Trabajar sobre `dev`
   (ver [03-como-trabajar.md](03-como-trabajar.md)). La cuenta del estudio necesita acceso a la organización en
   GitHub (`gh auth status`).
2. **Rama `feature/whatsapp-meta`**: al 12/12/2026 **solo existía en la máquina del desarrollador**, sin subir a
   GitHub, y choca con `dev`. Si se trabaja desde otro clon, primero hay que subirla desde esta máquina
   (`git push -u origin feature/whatsapp-meta`). Ver [04-proximos-pasos.md](04-proximos-pasos.md).
3. **Herramientas**: .NET 10 SDK, Node (versión en `frontend/.node-version`) con npm 11, Docker Desktop, `gh`.
   En esta máquina `dotnet` **no está en el PATH** de las shells de Claude: usar
   `"/c/Program Files/dotnet/dotnet.exe"` (Bash) o `& "C:\Program Files\dotnet\dotnet.exe"` (PowerShell).
4. **Base de desarrollo**: `docker compose -f deploy/docker-compose.dev.yml up -d` (PostgreSQL 17 en
   `127.0.0.1:5432`, usuario y contraseña `postgres`).
5. **User-secrets** del proyecto `ParqueSur.API` (se guardan por usuario de Windows en
   `%APPDATA%\Microsoft\UserSecrets`, así que en la misma máquina y el mismo usuario de Windows siguen estando; en
   otra máquina hay que cargarlos):
   - `ConnectionStrings:DefaultConnection` = `Host=localhost;Port=5432;Database=parquesur;Username=postgres;Password=postgres`
   - `Jwt:Key` = cualquier texto de 32 caracteres o más (solo desarrollo).
6. **Frontend**: `npm install` en `frontend/`. El servidor de desarrollo se levanta con la configuración `frontend`
   de `.claude/launch.json` (y la API con `api`).
7. **Comprobar** que todo anda: tests del backend (`dotnet test --solution backend.slnx` desde `backend/`, ~90 s,
   necesita el PostgreSQL de desarrollo) y del frontend (`npm test -- --watch=false` desde `frontend/`, ~10 s).
8. **Memoria**: opcional, recrear en la cuenta nueva las entradas de [05-memoria-de-claude.md](05-memoria-de-claude.md)
   (lo importante ya quedó también en `CLAUDE.md`).

## Primer mensaje sugerido para la cuenta nueva

> Leé `docs/handoff/README.md` y los documentos que enlaza, más `PENDING.md`. Después resumime en pocas líneas el
> estado del proyecto y qué proponés hacer primero.

## Qué **no** está en este repositorio (y dónde está)

Ningún secreto se versiona. Los tiene el desarrollador (no por chat ni por email):

- Contraseña de la base de Supabase (cambiada el 03/12/2026) y la cadena de conexión completa.
- Clave de la API de Brevo y `Jwt:Key` de producción (cargadas como variables `sync: false` en Render).
- **Clave privada de `age`** de los backups (generada el 08/12/2026). En la máquina del desarrollador hay una copia
  en `clave-backups.txt` en la raíz del repo, **ignorada por git**: tiene que pasar al gestor de contraseñas
  compartido (pendiente desde la Fase 0 del roadmap) y no quedar en una carpeta de trabajo.
- Contraseña de `qa-admin` del entorno de QA local.

Las cuentas de Render, Supabase y Brevo son **del estudio ZStudio** (acordado con el club, por ahora).
