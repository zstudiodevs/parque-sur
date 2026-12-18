# Pendiente

Plan de desarrollo de lo que falta, para llevar el registro entre sesiones. Al terminar algo, marcarlo con `[x]` y la fecha; al decidir algo, anotarlo en su sección. El detalle de lo que ya está hecho vive en `CLAUDE.md`.

Última revisión: 12/12/2026 (handoff a la cuenta del estudio: resumen ordenado en `docs/handoff/04-proximos-pasos.md`).

## Estado con el club

- **Demo del MVP hecha** (antes del 18/11/2026) con gente del club: resultado satisfactorio.
- **Piloto de hockey en marcha**: el 01/12/2026 el club quiso avanzar; desde el 03/12/2026 la app está en producción (Render + Supabase, cuentas del estudio ZStudio) y la comisión avisó a los socios, que ya la usan. Siguen abiertas las decisiones de la sección "Piloto de hockey" (alcance, cuotas, Admins, dominio).

## Prioridades

Orden acordado con la dirigencia (octubre 2026): **lo más importante es que los socios estén al día con la cuota**, con un aviso automático por **WhatsApp** (para los socios, por encima del email; dirigentes y entrenadores no lo necesitan tanto). El resto sigue el orden de la encuesta del club del 27/09/2026.

1. Fase 0 — Preparar la demo del MVP (hecha)
2. **Piloto de hockey — puesta en producción** (nuevo, noviembre 2026)
3. Fase 1 — Cuotas, deuda y aviso de cuota por WhatsApp
4. Fase 2 — Resto de lo prioritario para el club
5. Más adelante / técnico

---

## Piloto de hockey — puesta en producción

**Objetivo**: que el área de hockey use la app con socios reales, de forma estable y segura, y que extenderla al resto del club sea solo cargar datos. Lo marcado **(club)** depende de una decisión o un trámite del club; el resto se puede avanzar ya.

### Decisiones del club

- [ ] (club) **Alcance**: ¿solo inscriptos de hockey y sus familias, o todos los socios con solo hockey cargado? ¿Entran los entrenadores de todas las categorías de hockey?
- [ ] (club) **Cuotas**: ¿la app cobra la cuota completa del club o solo el arancel de hockey? Si es solo hockey, ¿un plan "Hockey" con cuota social 0 alcanza, o los socios siguen pagando la cuota social por fuera? Hasta decidirlo, se puede usar sin Billing (sin generar cuotas).
- [ ] (club) Quiénes son los **Admin** (y si hace falta un rol de tesorería) y quién responde las consultas de los socios.
- [ ] (club) **Dominio** (p. ej. `app.parquesur.com.ar`) y quién paga el hosting.
- [ ] (club) Fecha tentativa y si se arranca con un grupo chico (una o dos categorías) antes de abrir a todo hockey.

### Infraestructura

> **01/12/2026**: infraestructura de la empresa del usuario propone **Render** (API y frontend) + **Supabase**
> (PostgreSQL), lo que implica migrar de SQL Server a PostgreSQL. El plan por fases está en
> **`ROADMAP-DESPLIEGUE.md`** y reemplaza las dos tareas tachadas de abajo; HTTPS, backups, monitoreo, email, CI y
> lockout/rate limiting están cubiertos allí.

- [ ] ~~**Hosting**: elegir entre un VPS con el `docker compose` de `deploy/` (lo más barato y ya probado) o servicios administrados (App Service + Azure SQL, etc.). Recomendación para el piloto: VPS chico con Docker.~~ → Render + Supabase (`ROADMAP-DESPLIEGUE.md`).
- [ ] ~~**SQL Server en producción**: la edición Developer de `deploy/` **no tiene licencia para producción**. Opciones: SQL Server Express (gratis, hasta 10 GB por base: sobra para el piloto) o Azure SQL. Cambiar la imagen/`MSSQL_PID` en un `docker-compose.prod.yml`.~~ → migración a PostgreSQL (Fase 1 del roadmap).
- [ ] **HTTPS**: proxy delante del frontend (Caddy o Traefik con Let's Encrypt) y dominio apuntando al servidor. La API ya confía en `X-Forwarded-*` (`ASPNETCORE_FORWARDEDHEADERS_ENABLED`); revisar HSTS. No exponer el puerto de SQL Server.
- [x] **Copias de seguridad** (02/12/2026, `.github/workflows/backup.yml`, ver `deploy/README.md`): backup diario automático de la base a un lugar fuera del servidor, con retención (p. ej. 30 días), y **probar una restauración** antes de arrancar.
- [ ] **Compose de producción**: sin `mailpit`, sin Elastic (o con observabilidad liviana), sin el login `parquesur_tests`, imágenes con versión (no `:local`/`latest`) y `.env` de producción con secretos nuevos.
- [ ] **Monitoreo mínimo**: chequeo externo de `/health` con aviso (p. ej. UptimeRobot) y logs de la API rotados.

### Configuración y avisos

- [ ] `App:FrontendUrl`, `Cors:AllowedOrigins` y `Email:From` con el dominio real; `Jwt:Key` nueva.
- [ ] **Email real**: SMTP de un proveedor transaccional (Brevo, Mailgun, SES…) con SPF/DKIM en el dominio para no caer en spam. Activar `Notifications:EmailEnabled`.
- [ ] **WhatsApp**: hasta tener Meta (ver Fase 1.2), dejar `WhatsAppEnabled` apagado y usar el botón "Avisar por WhatsApp" de deudores.

### Robustez y seguridad

- [ ] **Salida durable** de emails y WhatsApp (outbox en la base): con socios reales, perder avisos al reiniciar ya importa (también en "Técnico").
- [x] **Lockout** por intentos fallidos en el login (5 seguidos → 15 min; recuperar la contraseña desbloquea) y **rate limiting** por IP en `login`, `register` y `forgot-password` (14/12/2026). Falta confirmar en los logs de Render que `ClientIp` es la IP del socio y no la de un proxy.
- [x] **Inyección en los textos** (18/12/2026, `TextRules`): nombres, direcciones, títulos y textos libres rechazan HTML y, en los nombres y títulos, también enlaces, para que nadie use un aviso del club como phishing. Decisión: los lugares, notas y motivos (los carga quien gestiona) sí admiten enlaces, por el mapa de la cancha.
- [ ] Correr `sql/check-unsafe-text.sql` en producción (solo lectura): busca textos guardados antes de esas reglas.
- [ ] **Paquetes con vulnerabilidades conocidas** (avisos NU1902/NU1903 del build, 18/12/2026): `Microsoft.AspNetCore.Identity.EntityFrameworkCore` y `Microsoft.Extensions.Identity.Core` 10.0.15, `Microsoft.Bcl.Cryptography` 10.0.2.
- [ ] **Content-Security-Policy** en el frontend (`render.yaml` y `nginx.conf`): no hay; los tokens viven en `localStorage`, así que limitaría el daño de un XSS.
- [x] **CI** (02/12/2026, Fase 5 del roadmap): `.github/workflows/ci.yml` en cada push y PR; Render despliega `main` solo si pasa (`render.yaml`).
- [ ] Limpieza periódica de refresh tokens vencidos o revocados.

### Datos y puesta en marcha

- [ ] **Base limpia** de producción (sin los datos de prueba de desarrollo): solo migraciones.
- [ ] **Carga inicial**: deporte Hockey con sus categorías reales, aranceles y planes; primer Admin con `sql/assign-roles.sql`.
- [ ] **Alta de socios**: decidir entre que cada socio se registre y pida la afiliación (más lento, pero cada uno carga sus datos) o una importación desde una planilla del club (afiliaciones ya aprobadas, menores incluidos). Para los que no tengan cuenta todavía, el Admin puede dar el alta en ventanilla.
- [ ] Si se cobra desde la app: **deudas iniciales** (hoy no hay carga de deuda anterior) y mes desde el que empieza a generar cuotas.
- [ ] **Asignar entrenadores** a sus categorías.

### Legal y comunicación

- [x] **Política de privacidad y términos** (Ley 25.326 de datos personales: hay datos de menores y teléfonos), visibles en el registro: `/privacy` y casilla obligatoria, con la fecha guardada en `PrivacyPolicyAcceptedAt` (03/12/2026). Falta: que el club revise el texto y, si corresponde, registrar la base ante la AAIP (consultar con el club).
- [ ] **Guía corta** para socios (registrarse, pedir la afiliación, contestar la citación) y para entrenadores y Admin.
- [ ] Canal para reportar problemas durante el piloto y criterio de "salió bien" para extenderlo al resto del club.

---

## Fase 0 — Preparar la demo del MVP

- [x] Recorrer en el navegador, con un Admin real, el panel de administración (`/admin` y sus `…/stats*`): cifras coherentes entre secciones y tarjetas que enlazan al listado filtrado (30/10/2026, con `claude-admin@parquesur.test`; ver `qa/00-preparacion/datos-de-prueba.md`).
- [x] Recorrer los flujos del entrenador: asignarlo desde el detalle del deporte, aterrizaje en `/coach`, plantel con contactos, partido con citación, horario de entrenamiento (valida fin > inicio) y suspensión con motivo; inicio con partido y entrenamiento suspendido; avisos a los jugadores (30/10/2026). Sin probar en el navegador: contestar la citación como jugador, editar/suspender el partido y "Restablecer".
- [x] Demo con gente del club, satisfactoria (antes del 18/11/2026). La base de demo limpia y el guion quedaron sin hacer; si hace falta otra demo (p. ej. para el presidente), retomarlos.

---

## Fase 1 — Cuotas, deuda y aviso de cuota por WhatsApp

**Objetivo**: al empezar cada mes, el titular de cada afiliación recibe un WhatsApp automático con el monto del mes a pagar (vence el día 10) y, si debe meses anteriores, la deuda discriminada por mes.

Ejemplo de mensaje:

> Hola, Juan. La cuota de noviembre de Parque Sur es de $ 45.000 y vence el 10/11. Además tienes pendiente: septiembre $ 42.000, octubre $ 42.000. Total a pagar: $ 129.000.

Depende de tres piezas, en este orden: **1.1 Billing** (sin cuotas generadas y pagos no hay deuda que informar), **1.2 canal WhatsApp** (se puede hacer en paralelo con 1.1) y **1.3 el aviso**, que las une.

### 1.1 Módulo `Billing` (cuotas, pagos y deuda)

Módulo nuevo con su schema `Billing` y las capas de siempre (EventId 13xxx / 14xxx). Detalle de lo hecho en `CLAUDE.md` ("Módulo Billing").

- [x] **`MonthlyCharge`** con la foto del detalle, vencimiento el 10 (constante `BillingConstants.DueDay`, no configurable por ahora), estados `Pending`/`PartiallyPaid`/`Paid`/`Voided` (23/10/2026).
- [x] **Generación**: `MonthlyChargesJob` una vez por mes (`Billing.Periods`) con `IMembershipFees` (Members.Application, misma regla que `MonthlyTotal`); recupera el mes si la API estuvo caída el día 1. Generar a mano la cuota de un mes (Admin) (23/10/2026).
- [x] **`Payment`** registrado por un Admin, aplicado a lo más viejo primero, anulable con motivo (23/10/2026).
- [x] **Deuda**, estado de cuenta, deudores y resumen del mes (23/10/2026).
- [x] API `/api/Billing/*` y `AuthorizationTests` (23/10/2026).
- [x] Frontend: "Cuotas y pagos" en "Mi afiliación" (titular) y en el detalle de la afiliación (Admin, con registrar pago, generar y anular), pantalla **Cuotas** (`/admin/debtors`) y sección en el panel (23/10/2026).
- [x] Notificación `PaymentRegistered` (en la app y por email) (23/10/2026).
- [x] Tests de todas las capas: backend 1309 y frontend 289, todos en verde (23/10/2026).
- [x] **Probarlo en el navegador** (30/10/2026): deudores (búsqueda y filtro), generar cuota (12 meses, sin los ya generados; se puede regenerar una anulada), registrar pago (propone lo que se debe, rechaza más que la deuda y fechas futuras, se aplica a lo más viejo primero), anular pago y cuota con motivo, "Cuotas y pagos" del titular, email y notificación `PaymentRegistered`. Encontrado:
  - [x] Anular un pago no avisaba al titular: ahora recibe `PaymentVoided` ("Anulamos tu pago de $ 50.000", con el motivo y el saldo; en la app y por email) (30/10/2026).
  - [x] En una cuota anulada, "Anulada" aparecía dos veces en la fila (y "Pagada" en las pagadas): el estado queda solo en la etiqueta; al lado del mes va el motivo de la anulación o el vencimiento (30/10/2026).
- [ ] Mientras no se confirmen las reglas (ver "Decisiones a confirmar"), quedaron así: las **suspendidas no pagan**; quien se activa **a mitad de mes empieza el mes siguiente** (o un Admin genera la cuota a mano); se aceptan **pagos parciales**, pero **no pagos mayores a la deuda** (sin saldo a favor); **sin recargo**; la deuda cuenta **desde el primer mes generado** (no hay carga de deudas anteriores).

### 1.2 Canal WhatsApp (módulo Notifications)

- [x] **Mientras tanto, a mano** (30/10/2026): "Avisar por WhatsApp" en cada deudor de **Cuotas** (`/admin/debtors`) abre `wa.me` con el recordatorio escrito (cuotas vencidas por mes, la que todavía no venció y el total) para mandarlo desde el teléfono del Admin. No necesita a Meta. El texto (`debtReminderMessage`) sirve de base para la plantilla.

- [x] **Canales configurables** (30/10/2026): `Notifications:EmailEnabled` y `Notifications:WhatsAppEnabled`, apagados por defecto. La app (la campanita) funciona siempre; con un canal apagado no se encola nada ni se generan archivos (decisión del 30/10: no sabemos qué almacenamiento habrá). El email de recuperar la contraseña sale igual.
- [x] Cola y dispatcher de WhatsApp como los del email (`WhatsAppQueue`/`WhatsAppDispatcher`) con `IWhatsAppTransport`: **`PickupDirectory`** (cada mensaje como `.txt`, para desarrollo y demo) y **log**; los tests de la API usan `WhatsAppCapture` (30/10/2026).
- [ ] Transporte **Meta WhatsApp Cloud API** (directo, con `PhoneNumberId` y token en user-secrets / `.env`).
- [ ] **Plantillas**: los mensajes que inicia el club tienen que usar plantillas aprobadas por Meta, con variables. Los parámetros **no admiten saltos de línea**, así que la deuda por mes va en una sola línea ("septiembre $ 42.000, octubre $ 42.000") o en una plantilla con un número fijo de variables. Definir las plantillas en código (nombre + idioma `es_AR` + parámetros) y documentar el texto que se cargó en Meta.
- [x] Teléfono: el E.164 que ya guarda Users. Sin teléfono, sin consentimiento o con el canal apagado, **email como respaldo** (si el canal de email está activo) (30/10/2026). Falta: respaldo por email cuando el envío por Meta falle.
- [x] **Consentimiento** (lo exige la política de WhatsApp Business): "Avisos por WhatsApp" en "Mi perfil", con fecha de aceptación (`WhatsAppConsentAt`). Arranca **sin consentimiento**: lo da el socio. Con el canal WhatsApp activo, el botón "Avisar por WhatsApp" de deudores se deshabilita para quien no consintió (30/10/2026).
- [ ] Decidir con el club si se pide el consentimiento al registrarse (hoy solo desde "Mi perfil").
- [ ] Opcional: webhook de estados de Meta (entregado / leído / fallido) para mostrarle al Admin a quién no le llegó.
- [x] `NewNotification.SendWhatsApp` (30/10/2026). Falta decidir con el club qué otros avisos salen por WhatsApp (citación, suspensiones).

### 1.2 bis Bonificaciones (pedido de producción, 11/12/2026)

- [x] **Plan bonificado** (11/12/2026): un plan que no se ofrece al público y solo asigna la oficina (Admin o Secretaría), p. ej. "Secretaría" de $30.000; su cuota es informativa y no se cobra. Con Hockey ($5.000), la cuota es de $5.000.
- [x] **Inscripción bonificada** (11/12/2026): la oficina bonifica el arancel de un deporte (cuando el socio no puede pagar todo, el club prioriza la cuota social); avisa al titular.
- [x] **Cambiar plan** de una afiliación activa o suspendida (11/12/2026), para pasar a alguien que ya es socio a un plan bonificado; avisa al titular.
- Decidido: en la cuota generada, lo bonificado va como renglón en $0 con "(bonificada)"/"(bonificado)". Una cuota ya emitida no se recalcula: se anula (si no tiene pagos) y se vuelve a generar con "Generar cuota".

### 1.2 ter Pedidos de la oficina (14/12/2026)

- [x] **Filtros de Afiliaciones por género y plan** (14/12/2026): género = afiliaciones con algún miembro (también los menores sin cuenta) de ese género; plan = uno de todos los planes. También por query params (`?gender=Female&planId=…`).
- [x] **Exportar a Excel** (14/12/2026) Afiliaciones, Inscripciones, Cuotas (deudores) y el plantel del entrenador, con los filtros aplicados y todas las filas (no solo la página; tope de 10.000). Lo arma la API con ClosedXML.

### 1.3 Aviso de cuota

- [x] `DuesRemindersJob` (30/10/2026): en cuanto se generan las cuotas, a cada **titular**: monto del mes, vencimiento, deuda anterior por mes y total. Una sola vez por cuota (`ReminderSentAt`), aunque se reinicie la API; no avisa cuotas ya vencidas.
- [x] En la app siempre (enlace al estado de cuenta); por WhatsApp si se puede y si no por email, según los canales activos (30/10/2026).
- [ ] Definir con el club si hay un **segundo aviso** antes del vencimiento (p. ej. el día 8 a quien todavía no pagó) y otro después del día 10 a los morosos.

### Decisiones a confirmar con el club

- [ ] ¿Las afiliaciones **suspendidas** generan cuota? ¿Y el mes en que se aprueba o se cancela una afiliación (mes completo, proporcional o desde el mes siguiente)?
- [ ] ¿Se aceptan **pagos parciales**? ¿Hay recargo por pagar después del día 10?
- [ ] ¿Qué medios de pago se registran y quién los carga (solo Admin, o también un rol de tesorería)?
- [ ] ¿Desde qué mes empieza a contar la deuda (no se puede generar deuda retroactiva sin datos)? ¿Hace falta cargar deudas iniciales a mano?
- [ ] Texto exacto de las plantillas y si incluyen datos para transferir (alias / CBU).
- [ ] Segundo aviso y aviso a morosos (ver 1.3).

### Trámites que tiene que hacer el club (en paralelo)

- [ ] Cuenta de **Meta Business** verificada y un **número de teléfono** del club dedicado a WhatsApp Business (no puede estar en uso en la app común de WhatsApp).
- [ ] Alta de la app en Meta for Developers con WhatsApp Cloud API y token permanente.
- [ ] Carga y aprobación de las plantillas (puede tardar de horas a días; los mensajes de tipo "utility" tienen costo por conversación).

---

## Fase 2 — Resto de lo prioritario para el club

En el orden sugerido (lo que reutiliza más de lo hecho va primero):

- [ ] **Resultados y estadísticas** de los partidos (marcador, goleadores/anotadores; aviso al entrenador cuando alguien no va, pendiente de Schedule).
- [ ] **Cartelera de novedades y comunicados del entrenador** (a toda la categoría, con notificación y WhatsApp/email), **compartir por WhatsApp** (enlaces `wa.me` con el texto armado).
- [ ] **Apto físico y ficha médica** (vencimiento del apto, aviso antes de que venza; acceso restringido a los datos médicos).
- [ ] **Listas para la liga** (exportar el plantel de una categoría con los datos que pide la liga). Base: el plantel ya se exporta a Excel (14/12/2026); falta saber qué columnas y formato pide la liga.
- [ ] **Cambio de categoría anual**: al empezar el año, proponer al Admin el cambio de las inscripciones cuya categoría ya no corresponde (hoy solo se listan en "Avisos" del panel).
- [ ] **Eventos del club**, **turnos de voluntariado**, **registro de ventas** (qué se vende, fecha límite de rendición, cantidad o monto mínimo a rendir) y **caja de eventos**.
- [x] **Rol Secretaría** (04/12/2026): rol de Identity `Secretary` con la política `Staff` (toda la administración salvo "Personal" y la gestión de partidos y entrenamientos).
- [x] **Subcomisión por deporte** (04/12/2026): asignación `SportCommitteeAssignment` (socio activo, deporte, desde/hasta) que asignan Admin y Secretaría desde el detalle del deporte; gestiona partidos, entrenamientos y ve el plantel de todas las categorías del deporte (pantalla "Subcomisión", `/committee`).
- [x] **Eventos del deporte** (04/12/2026): `SportEvent` (Schedule) de la subcomisión o un Admin, para todo el deporte o algunas categorías, con "Va / No va" opcional (sin respuesta cuenta como que no va); avisos al crear, cambiar y suspender; en el inicio, en el panel de la subcomisión, en el detalle del deporte (Admin) y en `/events/:id`. Pendiente: recordatorio del día anterior.
- [ ] **Roles del club**: `ClubPosition` (Presidente, Tesorero…, con historial `From`/`To`); útil también para permisos de tesorería en Billing.
- [ ] Mejoras de entrenadores: historial de asignaciones en la UI (`includeEnded`) y terminar las asignaciones automáticamente cuando el entrenador deja de ser socio.
- [ ] Avisos al celular (push) si siguen siendo necesarios después de WhatsApp.

## Más adelante (según el club)

Autorizaciones de viaje para menores, reglas por deuda (p. ej. no citar a quien debe; depende de Billing), descuentos familiares y becas, cuenta propia al cumplir 15 (aviso al titular y vincular la cuenta nueva al `Member` existente), permisos desde la app, consentimiento de uso de imagen, carnet digital y comisión directiva.

**Descartado por el club** (no construir sin que se pida): datos de emergencia, asistencia a entrenamientos, pago online, reserva de instalaciones, indumentaria, documentos del club y encuestas.

## Técnico

- [x] **CI** (02/12/2026): `.github/workflows/ci.yml` (backend con un servicio `postgres:17`, frontend con el build `render` y la imagen de la API).
- [ ] **Salida durable** de emails y WhatsApp (tabla outbox en lugar de la cola en memoria): con los avisos de cuota, perder mensajes al reiniciar la API ya importa.
- [x] Gestión de roles desde la API (04/12/2026): pantalla "Personal" (`/admin/staff`, solo Admin) con `/api/Staff`; `sql/assign-roles.sql` queda para el primer Admin.
- [ ] Registro con confirmación por email; cambio de email del usuario; borrado lógico desde la API; `Status` inicial del usuario (se crea con `None` y el login no lo comprueba).
- [x] Lockout por intentos fallidos en el login y límite de pedidos por IP (14/12/2026).
- [ ] Limpieza de refresh tokens vencidos o revocados.
- [ ] Preferencias de notificación por tipo y canal (desactivar emails o WhatsApp de ciertos avisos).
