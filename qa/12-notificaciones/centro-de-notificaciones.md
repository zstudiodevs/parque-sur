# Centro de notificaciones

**Objetivo:** demostrar que cada usuario ve solo sus notificaciones, de la más reciente a la más antigua:
- puede filtrar las no leídas;
- puede marcar una como leída al tocarla (navega a su enlace interno) o todas a la vez;
- el contador de la campana y del menú lateral se mantiene coherente.

**Alcance:** `/notifications`, `<app-notifications-button>` y el destino "Notificaciones" de la barra lateral.
**Precondiciones:** personas con varias notificaciones generadas por los flujos anteriores (Teresa tiene muchas).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 12/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| NOT-CEN-01 | P2 | Sin notificaciones | `qa-sin-afiliacion` → Notificaciones. | "Todavía no tienes notificaciones. Aquí verás las novedades de tu afiliación, tus inscripciones y el club." Sin el botón "Marcar todas como leídas". | `qa-sin-afiliacion`: "Todavía no tienes notificaciones. Aquí verás las novedades de tu afiliación, tus inscripciones y el club." Sin el botón "Marcar todas como leídas". | OK |
| NOT-CEN-02 | P1 | Lista | Teresa → Notificaciones. | Las más recientes primero. Cada una con el icono por tipo (afiliación, deporte, `event` para partidos, `fitness_center` para entrenamientos), el título, el cuerpo y la hora relativa ("recién", "hace 5 minutos", "ayer"; fecha desde los 7 días; la fecha completa en el tooltip). Las no leídas resaltadas: fondo, negrita y punto. | Teresa: más recientes primero; iconos por tipo (`badge` afiliación, `group` grupo, `sports` inscripciones, `event` partidos, `fitness_center` entrenamientos); título, cuerpo y hora relativa ("recién", "hace 3 minutos", "hace 11 horas"; no había avisos de más de un día para ver "ayer" ni la fecha) con la fecha completa en el tooltip ("12 de octubre de 2026 a las 10:57 a. m."). No leídas con fondo, negrita (700) y "Sin leer" para lectores de pantalla. | OK |
| NOT-CEN-03 | P1 | Contador | Comparar el número de no leídas con la campana (móvil) o con "Notificaciones" de la barra lateral (desktop) y con la pestaña "No leídas". | Los tres coinciden. | Desktop: "Notificaciones, 79 sin leer" en la barra lateral y "No leídas 79" en la pestaña; en móvil (375 px) la campana dice lo mismo ("Notificaciones, 79 sin leer", badge 79). Coinciden con el total real. | OK |
| NOT-CEN-04 | P1 | Abrir una notificación | Tocar una no leída de partido. | Se marca como leída (el contador baja 1) y navega a `/matches/{id}`. Las de afiliación van a `/membership`, las de entrenador a `/coach` y las de entrenamientos a `/`. | Una no leída de partido ("Citaron a Mía Menor…"): el contador baja de 75 a 74 y navega a `/matches/{id}`. Afiliación ("Tu afiliación se reactivó") e inscripción → `/membership`; entrenador (Elena, "Eres ayudante de…") → `/coach`; entrenamientos → `/` (TRN-HOR-03). | OK |
| NOT-CEN-05 | P1 | Filtro "No leídas" | Pestaña "No leídas". | Solo las no leídas, con el contador en la pestaña. Sin ninguna: "No tienes notificaciones sin leer." | "No leídas 72": 20 por página, todas no leídas, paginador "1–20 de 72". Sin ninguna (`qa-sin-afiliacion`): "No tienes notificaciones sin leer." | OK |
| NOT-CEN-06 | P1 | Marcar todas como leídas | "Marcar todas como leídas". | Todas pasan a leídas; el contador queda en 0 y desaparece de la campana; el botón se oculta. | "Marcar todas como leídas" (sin confirmación): ninguna queda resaltada, la campana pasa a "Notificaciones" sin número, la pestaña a "No leídas" sin contador y el botón desaparece. | OK |
| NOT-CEN-07 | P1 | Privacidad | Comparar las notificaciones de Teresa y Tamara. | Cada una ve solo las suyas (por ejemplo, Tamara no ve "Citaron a Lucía Menor…"). | Tamara (43 avisos) no ve ninguno de Teresa ("Citaron a Lucía Menor…", "Mía", etc.); Teresa ve los suyos y los de sus menores. | OK |
| NOT-CEN-08 | P2 | Tono negativo | Revisar las de rechazo, suspensión y baja. | El icono en tono de error. | Rechazo de inscripción, afiliación suspendida y suspensión de entrenamientos con el icono sobre fondo de error (rgb 147,0,10); los demás en el tono primario. | OK |
| NOT-CEN-09 | P2 | Paginado | Con más notificaciones que una página (Teresa). | El paginador en español; la página 2 continúa el orden sin repetir. | Teresa con 75: paginador en español ("1–20 de 75", "Página anterior"/"Página siguiente"); la página 2 sigue el orden sin repetir y la última termina en "Tu afiliación fue aprobada" (la más vieja). | OK |
| NOT-CEN-10 | P3 | Más de 99 no leídas | Si se llega a 100 o más (opcional). | La campana muestra "99+"; el `aria-label` dice el número real. | No ejecutado (opcional): Teresa llegó a 79 no leídas, no a 100. | No ejecutado |
| NOT-CEN-11 | P3 | Limpieza de notificaciones viejas | Las leídas de más de 90 días y cualquiera de más de 365 se borran solas. | **No ejecutable desde el frontend** (requiere el paso del tiempo). | No ejecutable desde el frontend. | No ejecutable desde el frontend |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
