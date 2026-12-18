# 3. Cómo se trabaja en este repositorio

Lo práctico para no tropezar. Los comandos completos están en `CLAUDE.md` ("Comandos backend", "Comandos frontend").

## Flujo de una tarea, de la rama a producción

1. `git fetch` y comparar `origin/dev` con `origin/main`. Si `dev` está atrasado, actualizarlo primero.
2. Sacar la rama **desde `dev`**: `feature/<algo>` o `fix/<algo>` (nombres en inglés, como las anteriores).
3. Implementar con sus tests (backend y frontend), actualizar `CLAUDE.md` y `PENDING.md`.
4. Correr los tests localmente (los dos lados) y, si cambia algo visible, probarlo en el navegador.
5. Commit en español y PR con **base `dev`** (`gh pr create --base dev`). El CI corre en el PR.
6. Mergear en `dev` cuando el desarrollador lo apruebe.
7. Paso aparte, cuando el desarrollador lo decida: PR de `dev` a `main` ("Merge pull request … from zstudiodevs/dev").
   Al mergear en `main`, Render **despliega solo** la API y el frontend después de que pase el CI.
8. En producción, la API migra la base al arrancar: **una migración nueva se aplica sola al desplegar**. Revisar bien
   las migraciones antes de llevarlas a `main` (hay socios reales).

No hacer commits ni push sin que el desarrollador lo pida. No mergear PR por cuenta propia.

## Levantar el entorno

```bash
docker compose -f deploy/docker-compose.dev.yml up -d          # PostgreSQL 17 de desarrollo
```

Base vacía → migrar todos los contextos de una vez (desde `backend/`):

```bash
ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=parquesur;Username=postgres;Password=postgres" "/c/Program Files/dotnet/dotnet.exe" run --project ParqueSur.Migrator
```

- API: configuración `api` de `.claude/launch.json` (`https://localhost:7272`). Frontend: configuración `frontend`
  (`http://localhost:4200`). Con el panel de navegador de Claude Code: `preview_start` con esos nombres.
- Primer Admin local: registrarse desde la app y correr `sql/assign-roles.sql` con el `user_id`
  (`docker exec -i parquesur-dev-postgres-1 psql -U postgres -d parquesur < sql/assign-roles.sql`). Después, los roles
  se dan desde Administración > Personal.
- Demo completa en Docker (como producción, con mailpit): `deploy/demo.ps1` o doble clic en `deploy/demo.cmd`.
- Emails en desarrollo: `.eml` en `backend/ParqueSur.API/App_Data/emails`; WhatsApp: `.txt` en `App_Data/whatsapp`.

## Trampas conocidas (de esta máquina y del stack)

- `dotnet` **no está en el PATH** de las shells de Claude: ruta completa `"/c/Program Files/dotnet/dotnet.exe"`.
- Con la API corriendo, el build falla (`MSB3027`, DLL bloqueadas): parar la API o compilar con
  `--configuration Release`.
- Tests del backend: `dotnet test --solution backend.slnx` (o `--project …`), **no** la sintaxis vieja de VSTest
  (Microsoft.Testing.Platform, `backend/global.json`). Necesitan el PostgreSQL de desarrollo encendido; crean y borran
  sus propias bases `parquesur_tests_*` y nunca tocan la de desarrollo.
- Un cambio de modelo sin migración hace fallar **todos** los tests de persistencia del módulo
  (`PendingModelChangesWarning`).
- **No correr dos `ng serve` a la vez** (comparten la caché de Vite: `NG0912` y campos de Material sin estilo). Si pasa:
  parar, borrar `frontend/.angular/cache/<versión>/parque-sur/vite` y volver a arrancar. Si Vite responde
  `504 Outdated Optimize Dep`, reiniciar `ng serve`.
- Panel de navegador de Claude Code oculto → no pinta fotogramas y las View Transitions bloquean la navegación: para
  pruebas funcionales, `delete Document.prototype.startViewTransition`.
- `curl` desde Git Bash con acentos en `-d '…'` → 400; usar un archivo UTF-8 con `--data-binary @archivo`.
- PostgreSQL: distingue mayúsculas (por eso `citext` e `ILike`); `DateTime` tiene que ser UTC; no proyectar a tuplas
  en consultas; en SQL a mano, identificadores entre comillas dobles (`"Members"."Members"`).
- Frontend en Vitest **sin aislamiento** entre archivos: `src/test-setup.ts` vacía `localStorage` y `sessionStorage`
  antes de cada test (un fallo así apareció en el CI y no en local).
- Angular elimina el espacio entre elementos (`<strong>…</strong> <span>…</span>`): usar `&nbsp;`.
- Signal Forms no admite `maxlength`/`required` en elementos con `[formField]` (NG8022): usar los validadores.

## Cómo verificar antes de dar algo por terminado

- Tests de las capas tocadas (y la suite completa antes de un PR).
- Si cambia la UI: probarla en el navegador con la cuenta que corresponda (socio, Admin, Secretaría, entrenador) y
  en móvil y escritorio (diseño mobile-first: <600, 600–1023, ≥1024 px).
- Casos de QA manual por pantalla en `qa/` (índice en `qa/README.md`); hay que actualizarlos si cambia un flujo.

## Estilo

- Todo lo visible, en **español** (Argentina, tuteo: "tienes", "Revisa"), con el nombre **"Parque Sur"** (con
  espacio). Mensajes de error de la API en inglés en `detail` y traducidos en el frontend por `code`.
- Código en inglés; documentación, commits y PR en español.
- Colores del club: azul `#003398` y negro `#010101`; siempre variables `--mat-sys-*`; el logo con
  `<app-club-logo>`.
