# Control de acceso

**Objetivo:** demostrar que nadie ve ni modifica lo que no le corresponde aunque escriba la URL a mano o cambie un id:
- las pantallas de Admin exigen el rol;
- los datos de otra afiliación, partido o plantel no se exponen;
- los enlaces de las notificaciones solo llevan a rutas internas.

**Alcance:** URLs directas con personas sin permiso; ids ajenos.
**Precondiciones:** ids de la afiliación de Teresa, de un partido de QA Primera F y de la categoría QA Sub 14 M (se
copian de la URL siendo Admin o Elena).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| TRV-ACC-01 | P1 | Detalle de afiliación ajena | `qa-individual` abre `/admin/memberships/{id de Teresa}`. | Redirige a Inicio (sin el rol Admin). No ve datos de Teresa. | | |
| TRV-ACC-02 | P1 | Listados de Admin | `qa-individual` abre `/admin/enrollments?view=all`, `/admin/plans/{id}`, `/admin/sports/{id}`. | Redirige a Inicio en todos. | | |
| TRV-ACC-03 | P1 | Partido ajeno | `qa-individual` y `qa-sin-afiliacion` abren `/matches/{id}`. | "Este partido no es de una categoría tuya ni tiene citado a nadie de tu grupo." | | |
| TRV-ACC-04 | P1 | Plantel ajeno | `qa-individual` abre `/coach/categories/{id}`. | "Solo quien entrena esta categoría puede ver su plantel." | | |
| TRV-ACC-05 | P1 | Notificación ajena | Teresa toca una notificación y anota su enlace; Tamara no tiene forma de ver la lista de Teresa. | Cada usuario solo lista y marca las suyas. | | |
| TRV-ACC-06 | P1 | Rol Admin quitado | Quitar el rol Admin a `qa-admin` (responsable del entorno, con SQL) y, con su sesión abierta, esperar 20 minutos (renovación del token) y navegar a `/admin`. Volver a asignarlo al terminar. | Tras la renovación, pierde el acceso a Administración: redirige a Inicio y la navegación no la muestra. Anotar si hace falta volver a entrar. | | |
| TRV-ACC-07 | P2 | Un socio gestiona solo lo suyo | `qa-adulto2` en Mi afiliación: revisar los menús de los demás miembros. | Sin acciones sobre Sofía, Mateo, Lucía, Tamara o Teresa; solo sobre sus propias inscripciones. | | |
| TRV-ACC-08 | P2 | Datos de contacto expuestos | Revisar qué personas ven teléfonos y emails ajenos. | Solo el Admin (detalle de afiliación) y el entrenador vigente (plantel). Un socio ve el email de los miembros de su propio grupo. Anotar cualquier otra exposición. | | |
| TRV-ACC-09 | P2 | Ids mal formados | Abrir `/admin/memberships/abc`, `/matches/abc`, `/coach/categories/abc` (con permisos). | Un mensaje de error controlado ("No se encontró lo que buscas." o el específico), sin pantalla en blanco. | | |
| TRV-ACC-10 | P3 | Rutas de invitado con sesión | Con sesión: `/reset-password?token=x`. | Redirige a Inicio (pantallas solo para invitados). | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
