# Horarios de entrenamiento

**Objetivo:** demostrar que quien entrena la categoría, o un Admin, carga los horarios fijos semanales (día, desde,
hasta, lugar), con el fin posterior al inicio, y que puede editarlos y quitarlos. Los jugadores, o el titular de los
menores sin cuenta, reciben un aviso por cada cambio real.

**Alcance:** sección "Entrenamientos" del plantel (`<app-category-trainings>`, `TrainingDialog`).
**Precondiciones:** Elena entrena QA Primera F (Teresa, Tamara y Lucía) y QA Sub 14 F (Mía).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| TRN-HOR-01 | P2 | Sin horarios | Plantel de QA Primera F. | "No hay horarios de entrenamiento. Cárgalos para que los jugadores los vean en su inicio." | | |
| TRN-HOR-02 | P1 | Crear un horario | "Nuevo horario" → Martes, 18:00 a 19:30, lugar `Cancha 2` → "Guardar". | El diálogo dice "Se repite todas las semanas. Los jugadores reciben un aviso." Aviso "Horario creado". En la lista: "Martes de 18:00 a 19:30" y "Cancha 2". Debajo, "Próximas dos semanas" con los dos martes ("Martes 13/10 · 18:00–19:30"…), cada uno con "Suspender". | | |
| TRN-HOR-03 | P1 | Aviso del horario nuevo | Entrar como Tamara y como Teresa. | Tamara: "Nuevo horario de entrenamiento: QA Primera F". Teresa: uno solo (por ella y por Lucía; uno por destinatario). Enlazan a Inicio (`/`) con el icono de entrenamiento. | | |
| TRN-HOR-04 | P1 | Segundo horario y orden | Agregar Jueves 18:00–19:30 y Lunes 17:00–18:00. | La lista queda ordenada con el lunes primero (Lunes, Martes, Jueves). Las próximas dos semanas, por fecha. | | |
| TRN-HOR-05 | P1 | Fin anterior al inicio | Desde 19:00, hasta 18:00. | "Tiene que ser después del inicio". Iguales: el mismo error. | | |
| TRN-HOR-06 | P2 | Campos obligatorios y lugar largo | Vaciar las horas; lugar de 201 caracteres. | "Indica la hora"; error de lugar ("El lugar es demasiado largo."). | | |
| TRN-HOR-07 | P1 | Editar | Menú (⋮) "Opciones del Martes de 18:00 a 19:30" → "Editar" → 18:30 a 20:00 → "Guardar". | Aviso "Horario actualizado"; la lista y las próximas fechas cambian. Los jugadores reciben "Cambió el horario de entrenamiento: QA Primera F". | | |
| TRN-HOR-08 | P2 | Editar sin cambios no avisa | "Editar" y "Guardar" sin tocar nada. | Ningún jugador recibe un aviso. | | |
| TRN-HOR-09 | P1 | Quitar | Menú del Lunes → "Quitar". | Confirmación "Quitar el horario": "Lunes de 17:00 a 18:00: se avisará a los jugadores que ya no se entrena ese día." Aviso "Horario quitado". Los jugadores reciben "Se quitó un horario de entrenamiento: QA Primera F". | | |
| TRN-HOR-10 | P2 | Cambiar el día descarta las suspensiones | Suspender el próximo jueves (TRN-SUS-01) y luego editar el horario del jueves para que sea el viernes. | Desaparece la suspensión del jueves (ya no corresponde). Los viernes aparecen sin suspender. | | |
| TRN-HOR-11 | P1 | Quien no entrena no gestiona | Plantel de otra categoría: no accesible (ENT-PLA-08). | No hay forma de llegar a los horarios de una categoría que no entrena. | | |
| TRN-HOR-12 | P2 | Admin | El Admin, ¿desde dónde gestiona los horarios? | Solo desde el plantel (que exige entrenar). Anotar como observación si el Admin no tiene pantalla propia. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
