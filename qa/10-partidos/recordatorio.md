# Recordatorio de partidos

**Objetivo:** demostrar que, desde las 18:00 del club (Argentina), el sistema recuerda los partidos de **mañana** a
los citados que no dijeron que no van, una sola vez por partido. A los que todavía no contestaron les recuerda que
falta confirmar. Si el partido de hoy no se recordó antes, se recuerda enseguida.

**Alcance:** notificaciones `MatchReminder`, vistas en la app. El proceso corre cada 15 minutos.
**Requisito de horario:** ejecutar **a partir de las 18:00 de Argentina**. Si no se puede esperar, los casos quedan
`No ejecutable desde el frontend`.
**Precondiciones:** Elena entrena QA Primera F; Teresa, Tamara y Lucía activas.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAR-REC-01 | P1 | Recordatorio de mañana | Antes de las 18:00, Elena crea un partido para **mañana** a las 15:00 citando a las tres. Tamara contesta "Va", Teresa contesta "No va" por Lucía y deja la suya sin responder. Esperar a las 18:15. | Tamara recibe "Mañana: QA Primera F vs …". Teresa recibe uno por ella ("Mañana: …", con "Falta confirmar la asistencia."). **No** recibe el de Lucía, que no va. | | |
| PAR-REC-02 | P1 | Una sola vez | Esperar otros 30 minutos (dos corridas más) y, si es posible, reiniciar la API. | No llegan recordatorios repetidos del mismo partido. | | |
| PAR-REC-03 | P2 | Partido de hoy no recordado | Después de las 18:00, crear un partido para **hoy** dentro de 3 horas, con citados. Esperar 15 minutos. | Llega "Hoy: QA Primera F vs …" a los citados que no dijeron que no van. | | |
| PAR-REC-04 | P2 | Antes de las 18:00 no se recuerda mañana | Crear un partido para mañana a las 10:00 de la mañana y mirar a las 17:45. | Todavía no llegó ningún recordatorio. | | |
| PAR-REC-05 | P2 | No se recuerda un suspendido | Crear un partido para mañana y suspenderlo antes de las 18:00. | No llega ningún recordatorio. | | |
| PAR-REC-06 | P2 | Menor sin cuenta | Con Lucía citada y sin responder. | Teresa recibe "Mañana juega Lucía Menor: …". | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
