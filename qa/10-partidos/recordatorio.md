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
| Claude (navegador integrado de la app, contra Docker) | 11-12/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAR-REC-01 | P1 | Recordatorio de mañana | Antes de las 18:00, Elena crea un partido para **mañana** a las 15:00 citando a las tres. Tamara contesta "Va", Teresa contesta "No va" por Lucía y deja la suya sin responder. Esperar a las 18:15. | Tamara recibe "Mañana: QA Primera F vs …". Teresa recibe uno por ella ("Mañana: …", con "Falta confirmar la asistencia."). **No** recibe el de Lucía, que no va. | A las 23:37 se creó "Recordatorio FC" para el 12/10 15:00: Tamara contestó "Va" y Teresa "No va" por Lucía. Hacia las 23:40: Tamara recibe "Mañana: QA Primera F vs Recordatorio FC" (sin "Falta confirmar"); Teresa recibe "Mañana: …" con "Falta confirmar la asistencia.". No hay recordatorio por Lucía. | OK |
| PAR-REC-02 | P1 | Una sola vez | Esperar otros 30 minutos (dos corridas más) y, si es posible, reiniciar la API. | No llegan recordatorios repetidos del mismo partido. | Hubo corridas a las ~23:40, ~23:55 y ~00:10: "Mañana: … Recordatorio FC" llegó una sola vez a cada destinatario, y después de la medianoche no se volvió a avisar como "Hoy:". | OK |
| PAR-REC-03 | P2 | Partido de hoy no recordado | Después de las 18:00, crear un partido para **hoy** dentro de 3 horas, con citados. Esperar 15 minutos. | Llega "Hoy: QA Primera F vs …" a los citados que no dijeron que no van. | "Empieza Ya" creado a las 00:05 para hoy a las 00:15: Tamara recibió "Hoy: QA Primera F vs Empieza Ya" ("…lunes 12/10 a las 00:15. Falta confirmar la asistencia.") en la corrida siguiente. | OK |
| PAR-REC-04 | P2 | Antes de las 18:00 no se recuerda mañana | Crear un partido para mañana a las 10:00 de la mañana y mirar a las 17:45. | Todavía no llegó ningún recordatorio. | La ejecución fue después de las 18:00. | No ejecutable desde el frontend |
| PAR-REC-05 | P2 | No se recuerda un suspendido | Crear un partido para mañana y suspenderlo antes de las 18:00. | No llega ningún recordatorio. | "Suspendido FC" (mañana, suspendido antes de la corrida): no generó recordatorio. | OK |
| PAR-REC-06 | P2 | Menor sin cuenta | Con Lucía citada y sin responder. | Teresa recibe "Mañana juega Lucía Menor: …". | Mía, sin responder en "Recordatorio Sub 14": Teresa recibe "Mañana juega Mía Menor: QA Sub 14 F vs Recordatorio Sub 14" con "Falta confirmar la asistencia.". | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
