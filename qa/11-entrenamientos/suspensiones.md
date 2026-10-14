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
| Claude (navegador integrado de la app, contra Docker) | 12/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| TRN-SUS-01 | P1 | Suspender con motivo | En el próximo jueves, "Suspender" → motivo `Lluvia` → "Suspender". | El diálogo "Suspender el entrenamiento" ("{día}. Se avisará a los jugadores."). Aviso "Entrenamiento suspendido". Ese día queda tachado o atenuado con el badge "Suspendido", "Lluvia" y el botón "Restablecer". | "Suspender el entrenamiento": "Jueves 15/10 de 18:00 a 19:30. Se avisará a los jugadores." con "Motivo (opcional)". "Entrenamiento suspendido"; la fila queda tachada (clase cancelled) con "Suspendido", "Lluvia" y "Restablecer". | OK |
| TRN-SUS-02 | P1 | Aviso de la suspensión | Entrar como Tamara y Teresa. | "Se suspende el entrenamiento: QA Primera F", con la fecha y el motivo. Teresa recibe uno solo. Icono de entrenamiento en tono negativo. | Tamara y Teresa reciben "Se suspende el entrenamiento: QA Primera F" ("QA Hockey · jueves 15/10 de 18:00 a 19:30. Motivo: Lluvia"); Teresa uno solo. Icono fitness_center en tono negativo (fondo de error). | OK |
| TRN-SUS-03 | P1 | Restablecer | "Restablecer" en ese jueves. | Aviso "Entrenamiento restablecido"; vuelve a "Suspender". Los jugadores reciben "Se vuelve a entrenar: QA Primera F". | "Restablecer": "Entrenamiento restablecido" y vuelve "Suspender". Los jugadores reciben "Se vuelve a entrenar: QA Primera F" ("…jueves 15/10 de 18:00 a 19:30, como siempre."). | OK |
| TRN-SUS-04 | P2 | Suspender sin motivo | Suspender el próximo martes sin escribir el motivo. | Se suspende; solo el badge "Suspendido", sin el texto del motivo. | Martes 13/10 suspendido sin motivo: la fila muestra solo "Suspendido"; el aviso no lleva "Motivo". En Inicio, el badge "Suspendido" sin texto. | OK |
| TRN-SUS-05 | P2 | Motivo largo | Escribir más de 200 caracteres. | El campo no deja pasar de 200. | El campo del motivo tiene `maxlength=200`: no deja escribir más de 200. | OK |
| TRN-SUS-06 | P2 | Hoy se puede suspender | Si hoy hay entrenamiento (crear un horario para el día de hoy), suspender el de hoy. | Se permite (es de hoy en adelante). | Horario Lunes 20:00–21:00 creado hoy (lunes 12/10): se suspende el de hoy con "Prueba de hoy" sin error. | OK |
| TRN-SUS-07 | P2 | Volver del diálogo | "Suspender" → "Volver". | No se suspende nada. | "Suspender" → escribir un motivo → "Volver": la fila sigue con "Suspender" y, al reabrir, el motivo está vacío. | OK |
| TRN-SUS-08 | P3 | Suspender dos veces | En dos ventanas con el plantel abierto, suspender el mismo día en las dos. | La segunda: "Ese entrenamiento ya está suspendido." | Dos ventanas: la segunda muestra en el diálogo "Ese entrenamiento ya está suspendido." (la lista de esa ventana sigue mostrando "Suspender" hasta recargar). | OK |
| TRN-SUS-09 | P3 | Restablecer uno que no está suspendido | En dos ventanas, restablecer en una y luego en la otra. | "Ese entrenamiento no está suspendido." | Restablecer en una ventana y luego en la otra: "Ese entrenamiento no está suspendido." (snackbar); la lista de esa ventana sigue mostrando "Suspendido" hasta recargar. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| TRN-SUS-08, TRN-SUS-09 | Baja | Cuando la API rechaza suspender o restablecer porque otra ventana ya lo hizo, el mensaje es correcto, pero la lista de "Próximas dos semanas" de esa ventana no se recarga: sigue mostrando el estado viejo ("Suspender" o "Suspendido") hasta recargar la página. Además, en un caso el error sale dentro del diálogo y en el otro en un snackbar. | Abrir el plantel en dos ventanas; suspender (o restablecer) el mismo día en la primera y luego en la segunda. |
