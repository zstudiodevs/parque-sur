# Próximos partidos en Inicio

**Objetivo:** demostrar que Inicio muestra la agenda de partidos de la persona desde hoy, ordenada por fecha:
- los de las categorías que entrena;
- aquellos en que está citado alguien por quien responde (él mismo o, si es titular, su grupo);
- los suspendidos también.

Se puede contestar desde ahí y se refresca solo al llegar una notificación.

**Alcance:** sección "Próximos partidos" de `/`.
**Precondiciones:** partidos de PAR-CRE (uno con citados, uno sin citados, uno suspendido).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAR-AGE-01 | P1 | Sin partidos | `qa-individual` → Inicio. | "No tienes partidos por delante. Cuando un entrenador te cite (a ti o a alguien de tu grupo), lo verás aquí para confirmar si vas." | | |
| PAR-AGE-02 | P1 | Jugador citado | Tamara → Inicio. | El partido en el que está citada, con su fila y los botones. | | |
| PAR-AGE-03 | P1 | El titular ve los de su grupo | Teresa → Inicio. | Los partidos donde están citados ella, Tamara o Lucía; una fila por cada uno de su grupo citado. | | |
| PAR-AGE-04 | P1 | La entrenadora ve los de sus categorías | Elena → Inicio. | Todos los partidos de QA Primera F y QA Sub 14 F, **incluido el que no tiene citados**, con el resumen de respuestas (sin botones, porque no está citada). | | |
| PAR-AGE-05 | P1 | Orden y suspendidos | Revisar la lista con varios partidos. | Ordenados por fecha; el suspendido aparece con el badge "Suspendido". | | |
| PAR-AGE-06 | P2 | Los partidos pasados salen | Tras jugarse el partido de PAR-CIT-12, mirar Inicio al día siguiente. | Ya no aparece (la agenda es desde el inicio del día de hoy en el club). El mismo día sigue apareciendo. | | |
| PAR-AGE-07 | P2 | Un miembro no citado del grupo | Adrián → Inicio. | Anotar si ve los partidos de Tamara y Lucía. Esperado: responde por él mismo y, solo si fuera titular, por su grupo. Adrián no es titular: **no** debería verlos. | | |
| PAR-AGE-08 | P1 | Se refresca con una notificación | Tamara con Inicio abierto. Elena crea un partido nuevo que la cita. | Llega el aviso (snackbar) y el partido nuevo aparece en Inicio sin recargar. | | |
| PAR-AGE-09 | P2 | Tocar la tarjeta | Tocar la fecha o el título de la tarjeta. | Abre el detalle `/matches/{id}`. | | |
| PAR-AGE-10 | P3 | Formato de la fecha | Revisar las tarjetas. | Formato corto "Sáb 17/10 · 15:00" (día abreviado en español, sin punto). | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
