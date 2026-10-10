# Miembros gestionados por el Admin

**Objetivo:** demostrar que el Admin puede:
- aprobar o rechazar de a uno los miembros que el titular sumó a una afiliación activa (el número de socio se asigna al
  aprobar);
- sumar miembros (nacen aprobados);
- quitar miembros (nunca al titular).

Cada acción avisa al miembro (si tiene cuenta) y al titular.

**Alcance:** menú de miembros en `/admin/memberships/:id` (`<app-member-list mode="admin">`) y el botón "Sumar".
**Precondiciones:** afiliación de Teresa activa con Benja Pendiente (AFI-GRU-14). Una cuenta descartable
`qa-extra@parquesur.test` (adulto, sin afiliación).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ADM-MIE-01 | P1 | Aprobar un miembro pendiente | Detalle de Teresa → menú (⋮) de Benja → "Aprobar". | Benja pasa a "Activo" con el número de socio siguiente. Teresa recibe "Se aprobó a Benja Pendiente". | | |
| ADM-MIE-02 | P1 | Rechazar un miembro pendiente | Teresa suma al menor "Rocío Rechazo" (9 años). Admin → ⋮ → "Rechazar". | Confirmación "¿Rechazar a Rocío?" ("No se sumará al grupo. El titular podrá volver a agregarlo."). Queda "Rechazado". Teresa recibe "No se aprobó a Rocío Rechazo". | | |
| ADM-MIE-03 | P1 | El Admin suma a un adulto | Detalle de Teresa → "Sumar" → "Alguien con cuenta (15+)" → `qa-extra@parquesur.test`. | Se suma **directamente activo** con número de socio. `qa-extra` recibe "Te sumaron al grupo de Teresa Titular"; Teresa, "Se sumó … a tu grupo". | | |
| ADM-MIE-04 | P1 | El Admin suma a un menor | "Sumar" → "Un menor de 15" → "Toto Admin" (7 años). | Activo con número. | | |
| ADM-MIE-05 | P1 | Quitar un miembro | ⋮ de `qa-extra` → "Quitar del grupo". | Confirmación "¿Quitar a {nombre} del grupo?" ("Dejará de ser socio con esta afiliación."). Queda "Dado de baja"; sus inscripciones terminan. `qa-extra` recibe "Ya no formas parte del grupo de Teresa Titular" y Teresa, "{nombre} ya no forma parte de tu grupo". | | |
| ADM-MIE-06 | P1 | El titular no se puede quitar | ⋮ de Teresa. | No tiene "Quitar del grupo". | | |
| ADM-MIE-07 | P2 | No se suma a un plan individual | Detalle de Iván. | No aparece "Sumar" (o, si se intenta, "Un plan individual solo admite al titular."). | | |
| ADM-MIE-08 | P2 | No se suma a una afiliación terminada | Detalle de la afiliación cancelada (ADM-CIC-08) o de la rechazada. | No aparece "Sumar". | | |
| ADM-MIE-09 | P2 | La persona quitada queda libre | `qa-extra` abre Mi afiliación. | Puede pedir un plan propio. | | |
| ADM-MIE-10 | P3 | Acciones según el estado del miembro | Revisar el menú de un miembro Activo, Pendiente, Rechazado y Dado de baja. | Pendiente: Aprobar / Rechazar / Quitar. Activo: Inscribir a un deporte / Quitar. Rechazado y Dado de baja: sin acciones. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
