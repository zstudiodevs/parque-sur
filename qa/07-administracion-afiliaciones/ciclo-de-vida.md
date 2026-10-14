# Ciclo de vida: suspender, reactivar y cancelar

**Objetivo:** demostrar las transiciones Activa ⇄ Suspendida y Activa/Suspendida → Cancelada, con sus efectos:
- Al suspender, las inscripciones pendientes y activas pasan a "Suspendida": no suman a la cuota ni a los conteos,
  pero siguen reservando el deporte.
- Al reactivar, vuelven a su estado anterior.
- Al cancelar, terminan.
- Cada cambio avisa a los socios con cuenta del grupo.

**Alcance:** acciones de la cabecera de `/admin/memberships/:id`.
**Precondiciones:**
- La afiliación de Iván activa, con dos inscripciones activas (QA Hockey y QA Básquet) y una pendiente: Iván pide
  QA Pádel (deporte descartable de DEP-ARA-11, con su categoría masculina 15+) y no se aprueba.
- Para cancelar, una afiliación **descartable**: alta en ventanilla de `qa-recupero` con QA Individual
  (ADM-VEN-01), con una inscripción activa.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ADM-CIC-01 | P1 | Suspender con confirmación | Detalle de Iván → "Suspender". | Confirmación "¿Suspender la afiliación?" con el botón "Suspender" (el foco en Cancelar). | Confirmación "¿Suspender la afiliación?" ("Sus miembros siguen en el grupo, pero la afiliación queda en pausa hasta que la reactives."), foco inicial en "Cancelar". | OK |
| ADM-CIC-02 | P1 | Efecto de suspender | Confirmar. | Aviso "Afiliación suspendida"; estado "Suspendida". Las inscripciones activas y pendientes pasan a "Suspendida". La cuota del detalle baja a $ 20.000 (solo el plan). | "Afiliación suspendida"; estado Suspendida; QA Hockey, QA Básquet y la pendiente de QA Pádel pasan a "Suspendida"; la cuota baja de $ 45.000 a $ 20.000. | OK |
| ADM-CIC-03 | P1 | Aviso al socio | Entrar como Iván. | Notificación "Tu afiliación está suspendida" ("…Consulta con la administración del club."). En Mi afiliación, el aviso de suspendida y las inscripciones suspendidas. | Iván recibe "Tu afiliación está suspendida" ("…Consulta con la administración del club."). En Mi afiliación: "Tu afiliación está suspendida. Acércate a la secretaría del club para regularizarla." y las inscripciones "Suspendida". | OK |
| ADM-CIC-04 | P1 | Una suspendida no cuenta en el panel ni en el plantel | Con Iván suspendido, ver el panel (Socios activos, Afiliaciones suspendidas, ingresos) y el conteo de QA Primera M en el detalle del deporte. | Iván no suma a "Socios activos" ni al ingreso estimado; "Afiliaciones suspendidas" = 1; QA Primera M no lo cuenta. | Panel con Iván suspendido: "Socios activos 12" (sin él), "Afiliaciones suspendidas 1", ingreso $ 170.000 sin su cuota. En el detalle de QA Hockey, QA Primera M queda sin inscriptos. | OK |
| ADM-CIC-05 | P2 | Una suspendida reserva el deporte | Con Iván suspendido, el Admin intenta inscribirlo de nuevo a QA Hockey desde el detalle. | No se permite (no aparece "Inscribir", o "Ya está inscripto (o tiene una solicitud) en ese deporte."). | Con la afiliación suspendida, el miembro no tiene menú de acciones (no se lo puede inscribir). | OK |
| ADM-CIC-06 | P2 | Una inscripción suspendida no se aprueba ni rechaza | Abrir el menú (⋯) de una inscripción suspendida. | No tiene "Aprobar inscripción" ni "Rechazar inscripción". Puede tener "Cambiar categoría" y "Dar de baja". | El menú de una inscripción suspendida solo tiene "Cambiar categoría" y "Dar de baja". | OK |
| ADM-CIC-07 | P1 | Reactivar | "Reactivar". | Aviso "Afiliación reactivada"; "Activa". Cada inscripción vuelve a su estado anterior: las activas "Inscripto" y la que estaba pendiente, "Pendiente". La cuota vuelve a $ 45.000. Iván recibe "Tu afiliación se reactivó". | "Afiliación reactivada"; QA Hockey y QA Básquet vuelven a "Inscripto" y QA Pádel a "Pendiente"; cuota $ 45.000. Iván recibe "Tu afiliación se reactivó". | OK |
| ADM-CIC-08 | P1 | Cancelar | Afiliación descartable de `qa-recupero` → "Cancelar". | Confirmación "¿Cancelar la afiliación?" con "Cancelar afiliación". Al confirmar: "Afiliación cancelada", estado "Cancelada", miembros "Finalizado", inscripciones "Baja". Sin acciones en la cabecera. | Rita (alta en ventanilla con QA Primera F activa): "¿Cancelar la afiliación?" ("Todos sus miembros dejarán de ser socios con ella. No se puede deshacer…") con "Cancelar afiliación". "Afiliación cancelada", estado Cancelada, miembro "Finalizado", sin acciones. La inscripción figura "Baja" en el listado de inscripciones (el detalle no muestra las inscripciones de un miembro finalizado). | OK |
| ADM-CIC-09 | P1 | Aviso de la cancelación | Entrar como `qa-recupero`. | Notificación "Tu afiliación fue dada de baja". Mi afiliación muestra "Tu afiliación anterior (QA Individual) fue cancelada." y la oferta de planes. | Rita recibe "Tu afiliación fue dada de baja" ("La afiliación al plan QA Individual se canceló."). Mi afiliación: "Tu afiliación anterior (QA Individual) fue cancelada." y la oferta de planes. | OK |
| ADM-CIC-10 | P2 | Cancelar una suspendida | Suspender otra afiliación descartable y cancelarla directamente. | Se cancela; las inscripciones suspendidas terminan en "Baja". | Paula: suspendida y después cancelada directamente: "Afiliación cancelada". | OK |
| ADM-CIC-11 | P2 | Un entrenador suspendido deja de serlo | Suspender la afiliación de `qa-entrenador` (después de 09). Entrar como ella. Reactivarla al terminar. | Mientras esté suspendida, no ve "Mis categorías" (no es socia activa) y el plantel le da "Solo quien entrena esta categoría puede ver su plantel.". Al reactivar, vuelve a verlas. | Ejecutado en la fase 09: con la afiliación de Elena suspendida entra a Inicio y no ve "Mis categorías"; al reactivar, vuelve a /coach con la sección. | OK |
| ADM-CIC-12 | P2 | Una cancelada libera al usuario | Tras ADM-CIC-08, `qa-recupero` pide un plan. | Puede pedirlo (ya no tiene afiliación viva). | Rita, con la afiliación cancelada, puede pedir QA Individual ("Solicitud enviada"); después la retiró. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
