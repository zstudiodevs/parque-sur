# 1. Contexto y estado del proyecto (al 12/12/2026)

## Qué es

**Parque Sur** es la app de gestión del **Club Parque Sur** (club deportivo argentino; zona horaria
`America/Argentina/Buenos_Aires`). La desarrolla el estudio **ZStudio**. Cubre:

- **Socios**: registro, perfil, afiliaciones (individuales y familiares, con menores de 15 sin cuenta) con aprobación
  de la oficina, número de socio.
- **Deportes**: deportes, categorías por género y edad deportiva, aranceles; inscripciones con aprobación.
- **Entrenadores y subcomisiones**: asignaciones con historial; plantel con contactos, partidos con citación y
  "Va / No va", entrenamientos con suspensiones, eventos del deporte.
- **Cuotas**: generación mensual, pagos que registra la oficina, deuda, deudores, aviso de la cuota, bonificaciones.
- **Avisos**: notificaciones en la app en tiempo real (SignalR), email (Brevo) y WhatsApp (con consentimiento; el
  envío automático por Meta está en una rama sin mergear).
- **Oficina**: roles `Admin` y `Secretary` (Secretaría), panel con estadísticas, pantalla "Personal".

Stack: backend .NET 10 (monolito modular, EF Core + PostgreSQL 17), frontend Angular 22 (zoneless, signals,
Material M3). Detalle técnico completo en `CLAUDE.md`.

## Personas y roles fuera del código

- **El club**: la **dirigencia** decide prioridades; la **comisión** probó la app; el **presidente** tenía que aprobar
  el piloto (lo aprobó: el 01/12/2026 el club quiso avanzar).
- **Infraestructura de la empresa del desarrollador** propuso Render + Supabase (01/12/2026).
- **El desarrollador** (ZStudio) guarda los secretos de producción y administra las cuentas.

## Cronología

| Fecha | Hito |
|---|---|
| Sep 2026 | Base: Users (JWT + refresh tokens), frontend Angular con la marca del club, Sports, Members, inscripciones, panel, entrenadores, suite de tests, reloj del club. |
| 27/09/2026 | El club responde la **encuesta de 36 funcionalidades** (prioritarias / más adelante / descartadas; ver 02-decisiones). |
| 28–29/09/2026 | Notificaciones en tiempo real, plantel de la categoría, Schedule (partidos, citación, recordatorios, entrenamientos), emails y recuperar la contraseña. |
| 10–12/10/2026 | Documentación de **QA manual** en `qa/` (casos por pantalla, datos de prueba). |
| Oct 2026 | Charla con la dirigencia: **lo más importante es que los socios estén al día con la cuota**, con aviso por **WhatsApp**. |
| 23/10/2026 | Módulo **Billing** (cuotas, pagos, deuda, deudores). |
| 30/10/2026 | Canales configurables, consentimiento de WhatsApp, aviso de la cuota, tests del frontend completos; recorrido en el navegador con un Admin real (panel, entrenador, Billing). Rama local `feature/whatsapp-meta` (envío por Meta con plantillas). |
| 03/11/2026 | Script `deploy/demo.ps1` (demo en Docker en un paso). |
| Antes del 18/11 | **Demo del MVP** con gente del club: satisfactoria → se propone un **piloto solo para hockey**. |
| 01/12/2026 | El club quiere avanzar con el piloto. Se elige **Render + Supabase**; plan en `ROADMAP-DESPLIEGUE.md`. |
| 02/12/2026 | Migración de **SQL Server a PostgreSQL 17**; API adaptada a Render (migrar al arrancar, Brevo, Dockerfile); frontend como sitio estático; **CI** y **backups** cifrados. |
| 03/12/2026 | **Desplegado en producción**. Política de privacidad obligatoria en el registro. La comisión lo probó y se publicó el aviso en el grupo de socios: **hay socios reales usándolo**. Contraseña de la base cambiada, backups activos. |
| 04/12/2026 | Rol **Secretaría** y pantalla "Personal"; **subcomisión** por deporte; **eventos del deporte**. |
| 08/12/2026 | Registro con máscara de fecha, dirección por partes y textos normalizados. Nuevo par de claves `age` (el del 03/12 se perdió); primer backup. |
| 09/12/2026 | Restauración del backup probada completa en un PostgreSQL vacío. QA de la demo para Secretaría (PR #3, rama `rc/demo-secretaria`). |
| 11/12/2026 | **Bonificaciones** (planes bonificados, inscripciones bonificadas, cambiar plan), pedido desde producción (PR #4 → `dev`, PR #5 `dev` → `main`). Correcciones de QA: email con dominio completo, "Recordarme", la ñ en las contraseñas (PR #6 → `dev`, PR #7 → `main`). Se acuerda el **flujo de ramas** con `dev`. |
| 12/12/2026 | Este handoff a la cuenta del estudio. |

## Qué está en producción

- `main` = `dev` = commit `4c100c9` ("Merge pull request #7"), desplegado por Render.
- **Frontend**: https://parquesur-app.onrender.com (Render Static Site `parquesur-app`).
- **API**: https://parquesur-api.onrender.com (Render Web Service `parquesur-api`, Docker, **plan free**: se apaga sin
  tráfico; el frontend muestra "Conectando con el servidor…" mientras arranca; `/health` anónimo).
- **Base**: proyecto Supabase **"ParqueSurDemo"**, región `us-east-1`, *session pooler*
  `aws-2-us-east-1.pooler.supabase.com:5432`, SSL obligatorio. La API migra al arrancar
  (`Database__MigrateOnStartup=true`).
- **Email**: Brevo por API HTTP (Render bloquea el SMTP saliente). Costó habilitar la cuenta por la verificación por
  SMS de Brevo. **Sin dominio propio** todavía: remitente sin SPF/DKIM del club (riesgo de spam).
- **WhatsApp**: canal apagado en producción; la oficina usa el botón "Avisar por WhatsApp" de Cuotas (abre `wa.me`).
- **Backups**: `.github/workflows/backup.yml` todos los días a las 06:00 UTC, `pg_dump` de los 6 schemas cifrado con
  `age`, como artifact de GitHub por 30 días (secreto `BACKUP_DATABASE_URL`, variable `BACKUP_AGE_RECIPIENT`).
- **CI**: `.github/workflows/ci.yml` en cada push y PR; Render despliega `main` solo si pasó (`checksPass`).
- **Cuentas**: Render, Supabase y Brevo en las cuentas del **estudio ZStudio** (acordado con el club, por ahora).
- Sin dominio, sin monitoreo externo, sin rate limiting ni lockout (ver 04-proximos-pasos).

## Ramas (al 12/12/2026)

| Rama | Dónde | Estado |
|---|---|---|
| `main` | GitHub | Producción. Solo recibe merges desde `dev`. |
| `dev` | GitHub | Integración. Las ramas nuevas salen de acá y vuelven por PR. Igual a `main`. |
| `feature/whatsapp-meta` | **Solo local** (máquina del desarrollador) | Un commit (`9d95081`, 30/10/2026): `MetaWhatsAppTransport`, `WhatsAppTemplates` (`aviso_general`, `cuota_del_mes`, `cuota_con_deuda`), tests y la guía `docs/whatsapp-meta.md`. Sin mergear porque **el club no decidió si paga el envío automático**. Salió de antes de la migración a PostgreSQL: **tiene conflictos con `dev`** (al menos `CLAUDE.md`, `PENDING.md` y configuración). |

Las ramas viejas (`rc/demo-secretaria`, `fix/*`, `feature/*` de diciembre) ya están mergeadas y borradas.

## Tests (último conteo documentado)

- Backend: **1725 tests** (~90 s) en `backend/Tests/`, contra PostgreSQL real.
- Frontend: **104 archivos `.spec.ts`, 592 tests** (~10 s), Vitest.
- Los dos corren en el CI. Al 11/12/2026 todo en verde (PR #6 y #7 pasaron el CI).

## Datos de prueba

- **Base de desarrollo local** (armada el 11/12/2026): Admin `admin@parquesur.test` y socia `marta@parquesur.test`
  (contraseña de ejemplo de `backend/ParqueSur.API/ParqueSur.API.http`), deporte "Hockey" (categoría "Primera",
  arancel $5.000), planes "Individual" ($20.000) y "Secretaría" (bonificado, $30.000), afiliación de Marta en
  "Secretaría" con Hockey bonificado.
- **QA manual**: elenco de cuentas `qa-*` y cuentas `claude-*` en `qa/00-preparacion/datos-de-prueba.md` (con sus
  contraseñas de prueba, solo para entornos locales). En la base PostgreSQL local existen `claude-admin@parquesur.test`
  (Admin) y `claude-secretaria@parquesur.test` (Secretaría).
- `qa/evidencias/` (no versionado): evidencias tomadas sobre **una copia de la base de producción**, con datos
  personales reales. No subir, no compartir.

## Fuentes que viven fuera del repo

- **Encuesta de funcionalidades del club** (27/09/2026): artifact de Claude en la cuenta personal,
  `https://claude.ai/artifact/RjJKcjHmYPsCGxRH2smYF3`. Puede no abrirse desde la cuenta del estudio; su contenido está
  resumido en 02-decisiones ("Prioridades del club").
- Conversaciones con el club (WhatsApp, reuniones): lo decidido quedó en `PENDING.md` y en 02-decisiones.
