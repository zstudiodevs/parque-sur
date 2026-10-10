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
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| NOT-RT-01 | P1 | Llega sin recargar | B en Mi afiliación. A aprueba una inscripción del grupo de Teresa. | En B, en uno o dos segundos: el contador +1 y un aviso emergente con el título y el botón "Ver". | | |
| NOT-RT-02 | P1 | "Ver" | Tocar "Ver" en el aviso. | Navega al enlace de la notificación (y la marca como leída, anotar). | | |
| NOT-RT-03 | P1 | En la pantalla de notificaciones | B en `/notifications`. A genera otra. | No aparece el aviso emergente; la lista se recarga sola con la nueva arriba y el contador sube. | | |
| NOT-RT-04 | P1 | Inicio se refresca | B en Inicio. Elena crea un partido citando a Teresa. | Llega el aviso y el partido aparece en "Próximos partidos" sin recargar. | | |
| NOT-RT-05 | P1 | Sobrevive al vencimiento del token | Dejar B abierta 20 minutos sin tocar nada. A genera una notificación. | Llega igual (la conexión renovó el token). | | |
| NOT-RT-06 | P2 | Se recupera de un corte | En B, Offline 1 minuto y luego Online. A genera una notificación mientras B está offline. | Al volver, B recarga el contador (incluye la que llegó en el corte) y vuelve a recibir en tiempo real. Puede tardar hasta 30 s en reconectar. | | |
| NOT-RT-07 | P2 | Cerrar sesión desconecta | B cierra sesión y entra Tamara en la misma ventana. A genera una notificación para Teresa. | Tamara no ve la notificación de Teresa; su contador es el suyo. | | |
| NOT-RT-08 | P2 | Varias pestañas | Teresa en dos pestañas. | Las dos reciben la notificación y su contador. | | |
| NOT-RT-09 | P3 | Quien actúa no se avisa a sí mismo | Teresa retira una inscripción propia, o el titular hace una acción sobre su grupo. | Teresa no recibe la notificación de su propia acción. Si un Admin actúa sobre su **propia** afiliación sin que se conozca el actor (suspender, por ejemplo), sí la recibe (comportamiento documentado). | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
