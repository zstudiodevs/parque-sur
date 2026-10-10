# Centro de notificaciones

**Objetivo:** demostrar que cada usuario ve solo sus notificaciones, de la más reciente a la más antigua:
- puede filtrar las no leídas;
- puede marcar una como leída al tocarla (navega a su enlace interno) o todas a la vez;
- el contador de la campana y del menú lateral se mantiene coherente.

**Alcance:** `/notifications`, `<app-notifications-button>` y el destino "Notificaciones" de la barra lateral.
**Precondiciones:** personas con varias notificaciones generadas por los flujos anteriores (Teresa tiene muchas).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| NOT-CEN-01 | P2 | Sin notificaciones | `qa-sin-afiliacion` → Notificaciones. | "Todavía no tienes notificaciones. Aquí verás las novedades de tu afiliación, tus inscripciones y el club." Sin el botón "Marcar todas como leídas". | | |
| NOT-CEN-02 | P1 | Lista | Teresa → Notificaciones. | Las más recientes primero. Cada una con el icono por tipo (afiliación, deporte, `event` para partidos, `fitness_center` para entrenamientos), el título, el cuerpo y la hora relativa ("recién", "hace 5 minutos", "ayer"; fecha desde los 7 días; la fecha completa en el tooltip). Las no leídas resaltadas: fondo, negrita y punto. | | |
| NOT-CEN-03 | P1 | Contador | Comparar el número de no leídas con la campana (móvil) o con "Notificaciones" de la barra lateral (desktop) y con la pestaña "No leídas". | Los tres coinciden. | | |
| NOT-CEN-04 | P1 | Abrir una notificación | Tocar una no leída de partido. | Se marca como leída (el contador baja 1) y navega a `/matches/{id}`. Las de afiliación van a `/membership`, las de entrenador a `/coach` y las de entrenamientos a `/`. | | |
| NOT-CEN-05 | P1 | Filtro "No leídas" | Pestaña "No leídas". | Solo las no leídas, con el contador en la pestaña. Sin ninguna: "No tienes notificaciones sin leer." | | |
| NOT-CEN-06 | P1 | Marcar todas como leídas | "Marcar todas como leídas". | Todas pasan a leídas; el contador queda en 0 y desaparece de la campana; el botón se oculta. | | |
| NOT-CEN-07 | P1 | Privacidad | Comparar las notificaciones de Teresa y Tamara. | Cada una ve solo las suyas (por ejemplo, Tamara no ve "Citaron a Lucía Menor…"). | | |
| NOT-CEN-08 | P2 | Tono negativo | Revisar las de rechazo, suspensión y baja. | El icono en tono de error. | | |
| NOT-CEN-09 | P2 | Paginado | Con más notificaciones que una página (Teresa). | El paginador en español; la página 2 continúa el orden sin repetir. | | |
| NOT-CEN-10 | P3 | Más de 99 no leídas | Si se llega a 100 o más (opcional). | La campana muestra "99+"; el `aria-label` dice el número real. | | |
| NOT-CEN-11 | P3 | Limpieza de notificaciones viejas | Las leídas de más de 90 días y cualquiera de más de 365 se borran solas. | **No ejecutable desde el frontend** (requiere el paso del tiempo). | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
