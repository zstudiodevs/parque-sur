# Roadmap

> **Histórico (septiembre de 2026)**: todo lo de este documento está hecho. El plan vigente está en `PENDING.md`, el
> despliegue en `ROADMAP-DESPLIEGUE.md` y el estado para retomar el proyecto en `docs/handoff/README.md`.

Próximos pasos, según las prioridades que marcó el club (encuesta de funcionalidades, 27/09/2026). La fase 1 (base de
comunicación) empezó con las notificaciones en la app, ya implementadas.

## 1. Plantel de la categoría — hecho (28/09/2026)

`GET /api/Coaches/me/categories/{id}/players` (solo para quien entrena hoy la categoría) y la pantalla
`/coach/categories/:id`, enlazada desde "Mis categorías": jugadores activos y pendientes con edad deportiva, número de
socio y contacto (teléfono, WhatsApp y email), más el del titular para los menores de 18. Se reutiliza para las
citaciones de la fase 2.

## 2. Agenda: entrenamientos y partidos con citación (fase 2) — hecho (29/09/2026)

- **Primera entrega**: módulo `Schedule` con partidos, citación desde el plantel, "va / no va" (el titular contesta por
  su grupo), avisos (citación, cambios, suspensión) y "Próximos partidos" en `Home`.
- **Segunda entrega**: entrenamientos (horarios fijos por categoría, suspender y restablecer un día, con aviso a los
  jugadores), "Entrenamientos de la semana" en `Home` y recordatorio de los partidos (desde las 18:00 del día anterior,
  a los citados que no dijeron que no van; proceso periódico).

## 3. Envío de emails y recuperar la contraseña — hecho (29/09/2026)

- Los avisos importantes salen también por email, con el mismo texto que en la app: cambios de la afiliación
  (aprobación, rechazo, suspensión, reactivación, baja), citaciones, cambios, suspensiones y recordatorios de partidos,
  y suspensiones de entrenamientos. El resto queda solo en la app.
- "¿Olvidaste tu contraseña?" en el login: enlace por email que vale una hora y una sola vez; al usarlo se cierran todas
  las sesiones.
- En desarrollo los emails quedan como archivos `.eml` en `backend/ParqueSur.API/App_Data/emails`; en `deploy/` los
  recibe mailpit (http://localhost:8025).
- **Pendiente del club**: elegir el proveedor real (SMTP del club, o un servicio como SendGrid o Resend) y conseguir sus
  credenciales y un remitente del dominio del club. Se configura con la sección `Email` (sin cambiar código).

## Pendientes chicos

- Limpieza de notificaciones viejas — hecho: cada 6 horas se borran las leídas de más de 90 días y cualquiera de más
  de un año.
- Revisar en el navegador con un Admin real el panel de administración y los flujos del entrenador (plantel, partidos,
  entrenamientos): hace falta la contraseña de `sports-admin@`, o asignar el rol Admin a una cuenta de prueba con
  `sql/assign-roles.sql`.
