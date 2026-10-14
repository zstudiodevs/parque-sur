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
| Claude (navegador integrado de la app, contra Docker) | 12/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| TRV-ACC-01 | P1 | Detalle de afiliación ajena | `qa-individual` abre `/admin/memberships/{id de Teresa}`. | Redirige a Inicio (sin el rol Admin). No ve datos de Teresa. | Iván abre `/admin/memberships/{id de Teresa}`: redirige a Inicio ("Hola, Iván") sin mostrar datos. | OK |
| TRV-ACC-02 | P1 | Listados de Admin | `qa-individual` abre `/admin/enrollments?view=all`, `/admin/plans/{id}`, `/admin/sports/{id}`. | Redirige a Inicio en todos. | `/admin/enrollments?view=all`, `/admin/plans/{id}`, `/admin/sports/{id}` y `/admin`: todos redirigen a Inicio. | OK |
| TRV-ACC-03 | P1 | Partido ajeno | `qa-individual` y `qa-sin-afiliacion` abren `/matches/{id}`. | "Este partido no es de una categoría tuya ni tiene citado a nadie de tu grupo." | Iván y Sergio abren `/matches/{id}` de QA Primera F: "Este partido no es de una categoría tuya ni tiene citado a nadie de tu grupo." | OK |
| TRV-ACC-04 | P1 | Plantel ajeno | `qa-individual` abre `/coach/categories/{id}`. | "Solo quien entrena esta categoría puede ver su plantel." | Iván abre `/coach/categories/{QA Sub 14 M}`: "Solo quien entrena esta categoría puede ver su plantel." (con el enlace "Mis categorías" arriba aunque no entrena). | OK |
| TRV-ACC-05 | P1 | Notificación ajena | Teresa toca una notificación y anota su enlace; Tamara no tiene forma de ver la lista de Teresa. | Cada usuario solo lista y marca las suyas. | Cada usuario solo lista y cuenta las suyas (NOT-CEN-07, NOT-RT-07); la app no ofrece forma de ver o marcar las de otro. | OK |
| TRV-ACC-06 | P1 | Rol Admin quitado | Quitar el rol Admin a `qa-admin` (responsable del entorno, con SQL) y, con su sesión abierta, esperar 20 minutos (renovación del token) y navegar a `/admin`. Volver a asignarlo al terminar. | Tras la renovación, pierde el acceso a Administración: redirige a Inicio y la navegación no la muestra. Anotar si hace falta volver a entrar. | Rol quitado por SQL con la sesión abierta: al renovarse el token (11:56) el JWT llega sin `role` y la navegación deja de mostrar Administración; una acción de admin da "No tienes permisos para hacer esto."; desde Inicio, `/admin` y `/admin/memberships` redirigen a Inicio, sin volver a entrar. Pero estando ya dentro de `/admin/...`, navegar a `/admin` abre el panel con "No tienes permisos…" en cada bloque (ver Hallazgos). Rol restaurado y comprobado con un nuevo login. | OK |
| TRV-ACC-07 | P2 | Un socio gestiona solo lo suyo | `qa-adulto2` en Mi afiliación: revisar los menús de los demás miembros. | Sin acciones sobre Sofía, Mateo, Lucía, Tamara o Teresa; solo sobre sus propias inscripciones. | Adrián: solo su fila tiene menú ("Inscribir a un deporte") y acciones en sus inscripciones; ninguna sobre Teresa, Tamara ni los menores. | OK |
| TRV-ACC-08 | P2 | Datos de contacto expuestos | Revisar qué personas ven teléfonos y emails ajenos. | Solo el Admin (detalle de afiliación) y el entrenador vigente (plantel). Un socio ve el email de los miembros de su propio grupo. Anotar cualquier otra exposición. | Adrián (socio) ve los emails de los miembros de su grupo y ningún teléfono; el entrenador ve teléfonos y emails en el plantel; el Admin en el detalle. Exposición extra: Adrián ve también el email de Ezequiel, ya dado de baja del grupo (ver Hallazgos). | OK |
| TRV-ACC-09 | P2 | Ids mal formados | Abrir `/admin/memberships/abc`, `/matches/abc`, `/coach/categories/abc` (con permisos). | Un mensaje de error controlado ("No se encontró lo que buscas." o el específico), sin pantalla en blanco. | Admin: `/admin/memberships/abc`, `/matches/abc`, `/coach/categories/abc`, `/admin/sports/abc`, `/admin/plans/abc` → "No se encontró lo que buscas."; con un Guid inexistente, "La afiliación no existe." / "El partido no existe.". Nunca pantalla en blanco. | OK |
| TRV-ACC-10 | P3 | Rutas de invitado con sesión | Con sesión: `/reset-password?token=x`. | Redirige a Inicio (pantallas solo para invitados). | Con sesión, `/reset-password?token=x`, `/forgot-password` y `/login` redirigen a Inicio. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| TRV-ACC-06 | Baja | Tras perder el rol Admin, si la persona ya estaba dentro de `/admin/...`, puede seguir navegando entre pantallas de administración (`/admin`, etc.): el `adminGuard` está en la ruta padre y no se vuelve a evaluar al cambiar de hija. Las pantallas solo muestran "No tienes permisos para hacer esto." (la API protege los datos). Desde fuera de `/admin` sí redirige. | Con un Admin en `/admin/sports/{id}`, quitarle el rol, esperar la renovación del token y navegar a `/admin`. |
| TRV-ACC-08 | Baja | Un socio del grupo ve el email de un miembro que ya fue dado de baja (Ezequiel Extra, "Dado de baja"), además de los miembros rechazados y quitados. | `qa-adulto2` → Mi afiliación. |
