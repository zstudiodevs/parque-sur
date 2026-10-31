# Pendiente

Plan de desarrollo de lo que falta, para llevar el registro entre sesiones. Al terminar algo, marcarlo con `[x]` y la fecha; al decidir algo, anotarlo en su sección. El detalle de lo que ya está hecho vive en `CLAUDE.md`.

Última revisión: 23/10/2026.

## Prioridades

Orden acordado con la dirigencia (octubre 2026): **lo más importante es que los socios estén al día con la cuota**, con un aviso automático por **WhatsApp** (para los socios, por encima del email; dirigentes y entrenadores no lo necesitan tanto). El resto sigue el orden de la encuesta del club del 27/09/2026.

1. Fase 0 — Preparar la demo del MVP
2. Fase 1 — Cuotas, deuda y aviso de cuota por WhatsApp
3. Fase 2 — Resto de lo prioritario para el club
4. Más adelante / técnico

---

## Fase 0 — Preparar la demo del MVP

- [x] Recorrer en el navegador, con un Admin real, el panel de administración (`/admin` y sus `…/stats*`): cifras coherentes entre secciones y tarjetas que enlazan al listado filtrado (30/10/2026, con `claude-admin@parquesur.test`; ver `qa/00-preparacion/datos-de-prueba.md`).
- [x] Recorrer los flujos del entrenador: asignarlo desde el detalle del deporte, aterrizaje en `/coach`, plantel con contactos, partido con citación, horario de entrenamiento (valida fin > inicio) y suspensión con motivo; inicio con partido y entrenamiento suspendido; avisos a los jugadores (30/10/2026). Sin probar en el navegador: contestar la citación como jugador, editar/suspender el partido y "Restablecer".
- [ ] Base de demo limpia: script o seed con datos creíbles (deportes y categorías reales del club, planes con cuotas, algunas familias con menores, un entrenador, partidos y entrenamientos próximos) en lugar de los datos de prueba mezclados de la base de desarrollo.
- [ ] Guion de la demo (qué se muestra y con qué usuario).

---

## Fase 1 — Cuotas, deuda y aviso de cuota por WhatsApp

**Objetivo**: al empezar cada mes, el titular de cada afiliación recibe un WhatsApp automático con el monto del mes a pagar (vence el día 10) y, si debe meses anteriores, la deuda discriminada por mes.

Ejemplo de mensaje:

> Hola, Juan. La cuota de noviembre de Parque Sur es de $ 45.000 y vence el 10/11. Además tenés pendiente: septiembre $ 42.000, octubre $ 42.000. Total a pagar: $ 129.000.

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
- [ ] **Listas para la liga** (exportar el plantel de una categoría con los datos que pide la liga).
- [ ] **Cambio de categoría anual**: al empezar el año, proponer al Admin el cambio de las inscripciones cuya categoría ya no corresponde (hoy solo se listan en "Avisos" del panel).
- [ ] **Eventos del club**, **turnos de voluntariado**, **registro de ventas** (qué se vende, fecha límite de rendición, cantidad o monto mínimo a rendir) y **caja de eventos**.
- [ ] **Roles del club**: `ClubPosition` (Presidente, Tesorero…, con historial `From`/`To`); útil también para permisos de tesorería en Billing.
- [ ] Mejoras de entrenadores: historial de asignaciones en la UI (`includeEnded`) y terminar las asignaciones automáticamente cuando el entrenador deja de ser socio.
- [ ] Avisos al celular (push) si siguen siendo necesarios después de WhatsApp.

## Más adelante (según el club)

Autorizaciones de viaje para menores, reglas por deuda (p. ej. no citar a quien debe; depende de Billing), descuentos familiares y becas, cuenta propia al cumplir 15 (aviso al titular y vincular la cuenta nueva al `Member` existente), permisos desde la app, consentimiento de uso de imagen, carnet digital y comisión directiva.

**Descartado por el club** (no construir sin que se pida): datos de emergencia, asistencia a entrenamientos, pago online, reserva de instalaciones, indumentaria, documentos del club y encuestas.

## Técnico

- [ ] **CI** (build + tests del backend con el SQL Server de `deploy/`, tests del frontend).
- [ ] **Salida durable** de emails y WhatsApp (tabla outbox en lugar de la cola en memoria): con los avisos de cuota, perder mensajes al reiniciar la API ya importa.
- [ ] Gestión de roles desde la API (hoy solo con `sql/assign-roles.sql`).
- [ ] Registro con confirmación por email; cambio de email del usuario; borrado lógico desde la API; `Status` inicial del usuario (se crea con `None` y el login no lo comprueba).
- [ ] Lockout por intentos fallidos en el login y limpieza de refresh tokens vencidos o revocados.
- [ ] Preferencias de notificación por tipo y canal (desactivar emails o WhatsApp de ciertos avisos).
