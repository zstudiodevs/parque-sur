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
| Claude (navegador integrado de la app, contra Docker) | 12/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| TRN-SEM-01 | P1 | Sin entrenamientos | `qa-individual` → Inicio. | "No hay entrenamientos esta semana para ti ni tu grupo." | Iván: "No hay entrenamientos esta semana para ti ni tu grupo." | OK |
| TRN-SEM-02 | P1 | Jugadora | Tamara → Inicio. | Los martes y jueves de los próximos 7 días: "Martes 13/10", "QA Primera F · 18:00–19:30", "QA Hockey · Cancha 2 · Tamara Teen" (o su nombre). | Tamara: "Martes 13/10" · "QA Primera F · 18:30–20:00" · "QA Hockey · Cancha 2 · Tamara Teen", y el jueves 15/10 (y el lunes de prueba de SUS-06). | OK |
| TRN-SEM-03 | P1 | Titular con varios del grupo | Teresa → Inicio. | QA Primera F (con "Teresa, Tamara, Lucía" o los nombres de su grupo que juegan) y QA Sub 14 F (Mía). Ordenados por fecha y hora. | Teresa: QA Primera F con "Lucía Menor, Tamara Teen, Teresa Titular" y el miércoles 14/10 QA Sub 14 F con Mía Menor (y las "Jugadora Uno…Siete" de su grupo cargadas antes). Ordenados por fecha y hora. | OK |
| TRN-SEM-04 | P1 | Entrenadora | Elena → Inicio. | Los de QA Primera F y QA Sub 14 F con "· Lo entrenas". | Elena: QA Primera F (lunes, martes, jueves) y QA Sub 14 F (miércoles 14/10), todos con "· Lo entrenas". | OK |
| TRN-SEM-05 | P1 | Suspendido | Con el jueves suspendido por "Lluvia". | Esa fila tachada o atenuada y el badge "Suspendido: Lluvia" (motivo completo en el tooltip). | El jueves 15/10 aparece tachado (clase cancelled) con el badge "Suspendido: Lluvia"; el badge tiene `title="Lluvia"`. | OK |
| TRN-SEM-06 | P2 | Solo 7 días | Con un horario semanal. | Aparece una sola fecha por horario dentro de los 7 días (no las dos semanas del plantel). | Con horarios semanales, cada uno aparece una sola vez (lunes 12, martes 13, miércoles 14, jueves 15); no aparecen los del 19/10 en adelante. | OK |
| TRN-SEM-07 | P1 | Se refresca con una notificación | Tamara con Inicio abierto; Elena suspende un martes. | Llega el aviso y la fila del martes pasa a "Suspendido" sin recargar. | Tamara con Inicio abierto: Elena restablece y luego suspende el martes 13/10 ("Cancha ocupada"). En cada caso llega el snackbar ("Se vuelve a entrenar…" / "Se suspende el entrenamiento…" con "Ver") y la fila cambia a "Suspendido: Cancha ocupada" sin recargar. | OK |
| TRN-SEM-08 | P2 | Una inscripción no activa no cuenta | Con "Clara Nueva" pendiente en QA Sub 14 F: Teresa no ve a Clara entre los nombres del miércoles hasta que la aprueben. | Solo cuentan las inscripciones activas. | Teresa inscribe a Clara Nueva en QA Sub 14 F ("Inscripción enviada: el club la revisará."): el miércoles de su Inicio no incluye a Clara. El Admin la aprueba ("Clara Nueva inscripto en QA Hockey") y Clara pasa a aparecer entre los nombres del miércoles. | OK |
| TRN-SEM-09 | P2 | Afiliación suspendida | Suspender la afiliación de Teresa y mirar su Inicio. Reactivarla al terminar. | Anotar el comportamiento. Esperado: sin inscripciones activas, no ve los entrenamientos de su grupo. | El Admin suspende la afiliación de Teresa: su Inicio muestra "No hay entrenamientos esta semana para ti ni tu grupo.". Al reactivarla vuelven todos (el Inicio se refrescó solo con el aviso). | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
