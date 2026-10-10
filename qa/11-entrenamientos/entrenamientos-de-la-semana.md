# Entrenamientos de la semana en Inicio

**Objetivo:** demostrar que Inicio muestra cada fecha concreta de entrenamiento de los próximos 7 días:
- de las categorías que la persona entrena (con "Lo entrenas");
- de las categorías donde juega alguien por quien responde (con los nombres de su grupo);
- los suspendidos, tachados y con su motivo.

Se refresca al llegar una notificación.

**Alcance:** sección "Entrenamientos de la semana" de `/`.
**Precondiciones:** horarios de QA Primera F (martes y jueves) y de QA Sub 14 F (crear Miércoles 17:00–18:30); un
jueves suspendido con "Lluvia".

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| TRN-SEM-01 | P1 | Sin entrenamientos | `qa-individual` → Inicio. | "No hay entrenamientos esta semana para ti ni tu grupo." | | |
| TRN-SEM-02 | P1 | Jugadora | Tamara → Inicio. | Los martes y jueves de los próximos 7 días: "Martes 13/10", "QA Primera F · 18:00–19:30", "QA Hockey · Cancha 2 · Tamara Teen" (o su nombre). | | |
| TRN-SEM-03 | P1 | Titular con varios del grupo | Teresa → Inicio. | QA Primera F (con "Teresa, Tamara, Lucía" o los nombres de su grupo que juegan) y QA Sub 14 F (Mía). Ordenados por fecha y hora. | | |
| TRN-SEM-04 | P1 | Entrenadora | Elena → Inicio. | Los de QA Primera F y QA Sub 14 F con "· Lo entrenas". | | |
| TRN-SEM-05 | P1 | Suspendido | Con el jueves suspendido por "Lluvia". | Esa fila tachada o atenuada y el badge "Suspendido: Lluvia" (motivo completo en el tooltip). | | |
| TRN-SEM-06 | P2 | Solo 7 días | Con un horario semanal. | Aparece una sola fecha por horario dentro de los 7 días (no las dos semanas del plantel). | | |
| TRN-SEM-07 | P1 | Se refresca con una notificación | Tamara con Inicio abierto; Elena suspende un martes. | Llega el aviso y la fila del martes pasa a "Suspendido" sin recargar. | | |
| TRN-SEM-08 | P2 | Una inscripción no activa no cuenta | Con "Clara Nueva" pendiente en QA Sub 14 F: Teresa no ve a Clara entre los nombres del miércoles hasta que la aprueben. | Solo cuentan las inscripciones activas. | | |
| TRN-SEM-09 | P2 | Afiliación suspendida | Suspender la afiliación de Teresa y mirar su Inicio. Reactivarla al terminar. | Anotar el comportamiento. Esperado: sin inscripciones activas, no ve los entrenamientos de su grupo. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
