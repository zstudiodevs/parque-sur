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
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ADM-CIC-01 | P1 | Suspender con confirmación | Detalle de Iván → "Suspender". | Confirmación "¿Suspender la afiliación?" con el botón "Suspender" (el foco en Cancelar). | | |
| ADM-CIC-02 | P1 | Efecto de suspender | Confirmar. | Aviso "Afiliación suspendida"; estado "Suspendida". Las inscripciones activas y pendientes pasan a "Suspendida". La cuota del detalle baja a $ 20.000 (solo el plan). | | |
| ADM-CIC-03 | P1 | Aviso al socio | Entrar como Iván. | Notificación "Tu afiliación está suspendida" ("…Consulta con la administración del club."). En Mi afiliación, el aviso de suspendida y las inscripciones suspendidas. | | |
| ADM-CIC-04 | P1 | Una suspendida no cuenta en el panel ni en el plantel | Con Iván suspendido, ver el panel (Socios activos, Afiliaciones suspendidas, ingresos) y el conteo de QA Primera M en el detalle del deporte. | Iván no suma a "Socios activos" ni al ingreso estimado; "Afiliaciones suspendidas" = 1; QA Primera M no lo cuenta. | | |
| ADM-CIC-05 | P2 | Una suspendida reserva el deporte | Con Iván suspendido, el Admin intenta inscribirlo de nuevo a QA Hockey desde el detalle. | No se permite (no aparece "Inscribir", o "Ya está inscripto (o tiene una solicitud) en ese deporte."). | | |
| ADM-CIC-06 | P2 | Una inscripción suspendida no se aprueba ni rechaza | Abrir el menú (⋯) de una inscripción suspendida. | No tiene "Aprobar inscripción" ni "Rechazar inscripción". Puede tener "Cambiar categoría" y "Dar de baja". | | |
| ADM-CIC-07 | P1 | Reactivar | "Reactivar". | Aviso "Afiliación reactivada"; "Activa". Cada inscripción vuelve a su estado anterior: las activas "Inscripto" y la que estaba pendiente, "Pendiente". La cuota vuelve a $ 45.000. Iván recibe "Tu afiliación se reactivó". | | |
| ADM-CIC-08 | P1 | Cancelar | Afiliación descartable de `qa-recupero` → "Cancelar". | Confirmación "¿Cancelar la afiliación?" con "Cancelar afiliación". Al confirmar: "Afiliación cancelada", estado "Cancelada", miembros "Finalizado", inscripciones "Baja". Sin acciones en la cabecera. | | |
| ADM-CIC-09 | P1 | Aviso de la cancelación | Entrar como `qa-recupero`. | Notificación "Tu afiliación fue dada de baja". Mi afiliación muestra "Tu afiliación anterior (QA Individual) fue cancelada." y la oferta de planes. | | |
| ADM-CIC-10 | P2 | Cancelar una suspendida | Suspender otra afiliación descartable y cancelarla directamente. | Se cancela; las inscripciones suspendidas terminan en "Baja". | | |
| ADM-CIC-11 | P2 | Un entrenador suspendido deja de serlo | Suspender la afiliación de `qa-entrenador` (después de 09). Entrar como ella. Reactivarla al terminar. | Mientras esté suspendida, no ve "Mis categorías" (no es socia activa) y el plantel le da "Solo quien entrena esta categoría puede ver su plantel.". Al reactivar, vuelve a verlas. | | |
| ADM-CIC-12 | P2 | Una cancelada libera al usuario | Tras ADM-CIC-08, `qa-recupero` pide un plan. | Puede pedirlo (ya no tiene afiliación viva). | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
