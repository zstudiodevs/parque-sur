# Notificaciones en tiempo real

**Objetivo:** demostrar que una notificación nueva llega al instante, sin recargar:
- sube el contador;
- muestra un aviso emergente con "Ver" (salvo en la propia pantalla de notificaciones, que se recarga sola);
- refresca Inicio.

También, que la conexión sobrevive a la renovación del token y se recupera de un corte.

**Alcance:** conexión SignalR (`NotificationsStore`), snackbar y recarga de Inicio y de Notificaciones.
**Precondiciones:** dos ventanas: Admin (A) y Teresa (B).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 12/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| NOT-RT-01 | P1 | Llega sin recargar | B en Mi afiliación. A aprueba una inscripción del grupo de Teresa. | En B, en uno o dos segundos: el contador +1 y un aviso emergente con el título y el botón "Ver". | Teresa en Mi afiliación; el Admin aprueba la inscripción de Toto Admin. Al instante: contador 72 → 73 y aviso "Inscripción a QA Hockey aprobada" con "Ver". | OK |
| NOT-RT-02 | P1 | "Ver" | Tocar "Ver" en el aviso. | Navega al enlace de la notificación (y la marca como leída, anotar). | "Ver" navega a `/notifications` (no al enlace de la notificación, `/membership`) y no la marca como leída (el contador sigue en 73). | Falla |
| NOT-RT-03 | P1 | En la pantalla de notificaciones | B en `/notifications`. A genera otra. | No aparece el aviso emergente; la lista se recarga sola con la nueva arriba y el contador sube. | Teresa en `/notifications`; el Admin rechaza la inscripción de Benja. Sin aviso emergente; la lista se recarga sola con "Inscripción a QA Hockey rechazada" arriba y el contador sube a 74. | OK |
| NOT-RT-04 | P1 | Inicio se refresca | B en Inicio. Elena crea un partido citando a Teresa. | Llega el aviso y el partido aparece en "Próximos partidos" sin recargar. | Teresa en Inicio; Elena crea "QA Primera F vs Tiempo Real QA" (sábado 17/10 15:00) citando a todas. Llega "Te citaron: …" con "Ver", el contador sube 2 (Teresa y Lucía) y el partido aparece en "Próximos partidos" sin recargar. | OK |
| NOT-RT-05 | P1 | Sobrevive al vencimiento del token | Dejar B abierta 20 minutos sin tocar nada. A genera una notificación. | Llega igual (la conexión renovó el token). | Pestaña de Teresa sin tocar 22 minutos (token vencido a las 11:11). A las 11:19 el Admin inscribe a Benja: llega "Nueva inscripción a QA Hockey" en vivo (contador 76 → 77). | OK |
| NOT-RT-06 | P2 | Se recupera de un corte | En B, Offline 1 minuto y luego Online. A genera una notificación mientras B está offline. | Al volver, B recarga el contador (incluye la que llegó en el corte) y vuelve a recibir en tiempo real. Puede tardar hasta 30 s en reconectar. | Pendiente: el navegador integrado no permite simular Offline. Ejecutar a mano con DevTools → Network → Offline. | Pendiente |
| NOT-RT-07 | P2 | Cerrar sesión desconecta | B cierra sesión y entra Tamara en la misma ventana. A genera una notificación para Teresa. | Tamara no ve la notificación de Teresa; su contador es el suyo. | En otra ventana: Teresa entra, cierra sesión y entra Tamara. Con la notificación de RT-05 para Teresa, Tamara no recibe nada y su contador sigue en 42. | OK |
| NOT-RT-08 | P2 | Varias pestañas | Teresa en dos pestañas. | Las dos reciben la notificación y su contador. | Teresa en dos pestañas; el Admin da de baja la inscripción de Benja: las dos muestran "Baja de QA Hockey" con "Ver" y el contador 78. | OK |
| NOT-RT-09 | P3 | Quien actúa no se avisa a sí mismo | Teresa retira una inscripción propia, o el titular hace una acción sobre su grupo. | Teresa no recibe la notificación de su propia acción. Si un Admin actúa sobre su **propia** afiliación sin que se conozca el actor (suspender, por ejemplo), sí la recibe (comportamiento documentado). | Teresa da de baja la inscripción de Toto y pide inscripciones para Toto y Benja: no recibe ningún aviso (contador sin cambios). No se probó el caso del Admin sobre su propia afiliación. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| NOT-RT-02 | Baja | El botón "Ver" del aviso emergente lleva al centro de notificaciones y no al enlace de la notificación, y no la marca como leída. Está hecho así a propósito (`NotificationsStore` navega a `/notifications`), pero no es lo que pide la especificación. | Con Teresa en Mi afiliación, aprobar una inscripción de su grupo y tocar "Ver". |
