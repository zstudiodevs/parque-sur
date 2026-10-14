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
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ADM-MIE-01 | P1 | Aprobar un miembro pendiente | Detalle de Teresa → menú (⋮) de Benja → "Aprobar". | Benja pasa a "Activo" con el número de socio siguiente. Teresa recibe "Se aprobó a Benja Pendiente". | Menú de Benja: Aprobar / Rechazar / Quitar del grupo. "Aprobar" → "Benja aprobado", Activo con N.º 12. Teresa recibe "Se aprobó a Benja Pendiente". | OK |
| ADM-MIE-02 | P1 | Rechazar un miembro pendiente | Teresa suma al menor "Rocío Rechazo" (9 años). Admin → ⋮ → "Rechazar". | Confirmación "¿Rechazar a Rocío?" ("No se sumará al grupo. El titular podrá volver a agregarlo."). Queda "Rechazado". Teresa recibe "No se aprobó a Rocío Rechazo". | Teresa suma a Rocío (9). Admin → Rechazar: "¿Rechazar a Rocío?" ("No se sumará al grupo. El titular podrá volver a agregarlo."); "Rocío rechazado", estado Rechazado sin menú. Teresa recibe "No se aprobó a Rocío Rechazo". | OK |
| ADM-MIE-03 | P1 | El Admin suma a un adulto | Detalle de Teresa → "Sumar" → "Alguien con cuenta (15+)" → `qa-extra@parquesur.test`. | Se suma **directamente activo** con número de socio. `qa-extra` recibe "Te sumaron al grupo de Teresa Titular"; Teresa, "Se sumó … a tu grupo". | qa-extra sumado activo con N.º 13 ("Miembro sumado"). Ezequiel recibe "Te sumaron al grupo de Teresa Titular" ("Ya formas parte de la afiliación.") y Teresa "Se sumó Ezequiel Extra a tu grupo". | OK |
| ADM-MIE-04 | P1 | El Admin suma a un menor | "Sumar" → "Un menor de 15" → "Toto Admin" (7 años). | Activo con número. | Toto Admin (7) activo con N.º 14; Teresa recibe "Se sumó Toto Admin a tu grupo". | OK |
| ADM-MIE-05 | P1 | Quitar un miembro | ⋮ de `qa-extra` → "Quitar del grupo". | Confirmación "¿Quitar a {nombre} del grupo?" ("Dejará de ser socio con esta afiliación."). Queda "Dado de baja"; sus inscripciones terminan. `qa-extra` recibe "Ya no formas parte del grupo de Teresa Titular" y Teresa, "{nombre} ya no forma parte de tu grupo". | "¿Quitar a Ezequiel del grupo?" ("Dejará de ser socio con esta afiliación."); "Ezequiel ya no está en el grupo"; queda "Dado de baja". Ezequiel recibe "Ya no formas parte del grupo de Teresa Titular" y Teresa "Ezequiel Extra ya no forma parte de tu grupo". | OK |
| ADM-MIE-06 | P1 | El titular no se puede quitar | ⋮ de Teresa. | No tiene "Quitar del grupo". | El menú de Teresa solo tiene "Inscribir a un deporte". | OK |
| ADM-MIE-07 | P2 | No se suma a un plan individual | Detalle de Iván. | No aparece "Sumar" (o, si se intenta, "Un plan individual solo admite al titular."). | Las afiliaciones individuales (Iván, Rita, Rodrigo) no tienen "Sumar". | OK |
| ADM-MIE-08 | P2 | No se suma a una afiliación terminada | Detalle de la afiliación cancelada (ADM-CIC-08) o de la rechazada. | No aparece "Sumar". | Las rechazadas y retiradas no tienen "Sumar" ni acciones. | OK |
| ADM-MIE-09 | P2 | La persona quitada queda libre | `qa-extra` abre Mi afiliación. | Puede pedir un plan propio. | Ezequiel ve la oferta de planes (puede pedir el suyo). | OK |
| ADM-MIE-10 | P3 | Acciones según el estado del miembro | Revisar el menú de un miembro Activo, Pendiente, Rechazado y Dado de baja. | Pendiente: Aprobar / Rechazar / Quitar. Activo: Inscribir a un deporte / Quitar. Rechazado y Dado de baja: sin acciones. | Pendiente: Aprobar / Rechazar / Quitar. Activo: Inscribir a un deporte / Quitar. Rechazado y Dado de baja: sin menú. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
