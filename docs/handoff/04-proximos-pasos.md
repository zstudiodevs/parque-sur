# 4. Próximos pasos

El detalle y el registro vivo están en `PENDING.md` y `ROADMAP-DESPLIEGUE.md`. Esto es el resumen ordenado al
12/12/2026, con lo que hay que resolver primero.

## Ya

1. **Rama `feature/whatsapp-meta`** (solo local, con conflictos con `dev`). Opciones:
   - **Recomendado**: subirla tal cual a GitHub para no perderla (`git push -u origin feature/whatsapp-meta`) y
     dejarla quieta hasta que el club decida pagar el envío por Meta. Cuando se retome, sacar una rama nueva de `dev`
     y traer el commit `9d95081` resolviendo los conflictos (es anterior a la migración a PostgreSQL y a Render: hay
     que revisar la configuración, `render.yaml`, `deploy/.env.example` y los tests de Notifications).
   - Si el club no va a usar Meta, puede quedar archivada (no borrarla: tiene la guía `docs/whatsapp-meta.md` con el
     texto de las plantillas).
2. **Clave privada de los backups**: pasarla de `clave-backups.txt` (raíz del repo, ignorado por git) a un gestor de
   contraseñas compartido del estudio. Sin esa clave, los backups no sirven.
3. **Acceso de la cuenta del estudio** a GitHub (`zstudiodevs/parque-sur`), Render, Supabase y Brevo, si no lo tenía.

## Piloto de hockey — lo que falta para estar "en producción de verdad"

Hoy ya hay socios reales usando la app sobre `*.onrender.com`. Falta:

- **Dominio** del club (`app.` y `api.`): CNAME en Render, actualizar `App__FrontendUrl`, `Cors__AllowedOrigins__0` y
  `frontend/src/environment/environment.render.ts`. Depende del club.
- **Email**: verificar el dominio en Brevo (SPF, DKIM, DMARC) y `Email__From` con el dominio.
- **Monitoreo**: UptimeRobot (o similar) sobre `/health` con aviso por email; en el plan free también evita que la
  API se apague (y que dejen de correr los procesos periódicos: cuotas del mes, avisos, recordatorios).
- Evaluar pasar la API a **Render Starter** (~US$7/mes): con el plan free los jobs solo corren mientras la API está
  despierta.
- **Rate limiting** en `login`, `register` y `forgot-password`; **lockout** por intentos fallidos; **HSTS**; limpieza
  periódica de refresh tokens vencidos.
- **Outbox durable** para emails y WhatsApp (hoy cola en memoria).
- Supabase: desactivar la Data API si no se usa (quedó anotado en el roadmap; confirmar en el panel).
- **Decisiones del club** (`PENDING.md`, "Piloto de hockey"): alcance (solo hockey o todos los socios), si la app cobra
  la cuota completa o solo el arancel, quiénes son los Admin, dominio y quién paga, fecha y grupo inicial.
- **Puesta en marcha**: categorías y aranceles reales de hockey, planes, Admins definitivos, entrenadores asignados,
  alta de socios (registro propio o importación desde planilla), mes desde el que se generan cuotas, guía corta para
  socios/entrenadores/Admins y canal para reportar problemas.
- Probar de nuevo la restauración de un backup cada tanto (la última, el 09/12/2026).

## Fase 1 — cuotas y WhatsApp (lo que queda)

- Confirmar con el club las reglas provisorias de Billing (suspendidas, prorrateo, parciales, recargo, deuda inicial,
  medios de pago, quién los carga, ¿rol de tesorería?).
- Segundo aviso antes del vencimiento (p. ej. día 8) y aviso a morosos después del 10: a definir con el club.
- WhatsApp por Meta: trámites del club (Meta Business verificada, número dedicado, app con token permanente, plantillas
  aprobadas), decidir si paga, y respaldo por email cuando Meta rechace. Opcional: webhook de estados.
- Decidir si el consentimiento de WhatsApp se pide al registrarse.

## Fase 2 — resto de lo prioritario (orden sugerido)

1. Resultados y estadísticas de partidos (y aviso al entrenador cuando alguien no va).
2. Cartelera de novedades, comunicados del entrenador, compartir por WhatsApp.
3. Apto físico y ficha médica (con aviso de vencimiento y acceso restringido).
4. Listas para la liga (exportar el plantel).
5. Cambio de categoría anual (hoy solo se listan en "Avisos" del panel).
6. Eventos del club, turnos de voluntariado, registro de ventas y caja de eventos.
7. Roles del club (`ClubPosition`: Presidente, Tesorero…, con historial).
8. Mejoras de entrenadores: historial en la UI, terminar asignaciones cuando el entrenador deja de ser socio.
9. Recordatorio del día anterior para los eventos del deporte.

## Técnico y de cuenta

- Registro con confirmación por email; cambio de email; borrado lógico desde la API; `Status` inicial del usuario
  (hoy `None` y el login no lo mira).
- Preferencias de notificación por tipo y canal.
- Aviso de los 15 años y vincular la cuenta nueva del menor a su `Member` existente.
- Sin probar en el navegador: contestar la citación como jugador, editar/suspender un partido y "Restablecer" un
  entrenamiento.
- Revisar el orden alfabético con tildes y ñ en PostgreSQL ("Álvarez", "Ñañez") — quedó sin marcar en la Fase 1 del
  roadmap de despliegue.
