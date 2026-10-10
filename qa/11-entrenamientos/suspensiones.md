# Suspender y restablecer un entrenamiento

**Objetivo:** demostrar que el entrenador:
- suspende un día concreto de un horario, de hoy en adelante, con un motivo opcional de hasta 200 caracteres;
- lo restablece;
- los jugadores reciben un aviso en cada caso (la suspensión, también por email);
- la suspensión se ve en Inicio.

**Alcance:** "Próximas dos semanas" del plantel (`CancelTrainingDialog`).
**Precondiciones:** horarios de martes y jueves en QA Primera F (TRN-HOR).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| TRN-SUS-01 | P1 | Suspender con motivo | En el próximo jueves, "Suspender" → motivo `Lluvia` → "Suspender". | El diálogo "Suspender el entrenamiento" ("{día}. Se avisará a los jugadores."). Aviso "Entrenamiento suspendido". Ese día queda tachado o atenuado con el badge "Suspendido", "Lluvia" y el botón "Restablecer". | | |
| TRN-SUS-02 | P1 | Aviso de la suspensión | Entrar como Tamara y Teresa. | "Se suspende el entrenamiento: QA Primera F", con la fecha y el motivo. Teresa recibe uno solo. Icono de entrenamiento en tono negativo. | | |
| TRN-SUS-03 | P1 | Restablecer | "Restablecer" en ese jueves. | Aviso "Entrenamiento restablecido"; vuelve a "Suspender". Los jugadores reciben "Se vuelve a entrenar: QA Primera F". | | |
| TRN-SUS-04 | P2 | Suspender sin motivo | Suspender el próximo martes sin escribir el motivo. | Se suspende; solo el badge "Suspendido", sin el texto del motivo. | | |
| TRN-SUS-05 | P2 | Motivo largo | Escribir más de 200 caracteres. | El campo no deja pasar de 200. | | |
| TRN-SUS-06 | P2 | Hoy se puede suspender | Si hoy hay entrenamiento (crear un horario para el día de hoy), suspender el de hoy. | Se permite (es de hoy en adelante). | | |
| TRN-SUS-07 | P2 | Volver del diálogo | "Suspender" → "Volver". | No se suspende nada. | | |
| TRN-SUS-08 | P3 | Suspender dos veces | En dos ventanas con el plantel abierto, suspender el mismo día en las dos. | La segunda: "Ese entrenamiento ya está suspendido." | | |
| TRN-SUS-09 | P3 | Restablecer uno que no está suspendido | En dos ventanas, restablecer en una y luego en la otra. | "Ese entrenamiento no está suspendido." | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
