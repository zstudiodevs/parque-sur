# Horarios de entrenamiento

**Objetivo:** demostrar que quien entrena la categoría, o un Admin, carga los horarios fijos semanales (día, desde,
hasta, lugar), con el fin posterior al inicio, y que puede editarlos y quitarlos. Los jugadores, o el titular de los
menores sin cuenta, reciben un aviso por cada cambio real.

**Alcance:** sección "Entrenamientos" del plantel (`<app-category-trainings>`, `TrainingDialog`).
**Precondiciones:** Elena entrena QA Primera F (Teresa, Tamara y Lucía) y QA Sub 14 F (Mía).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 12/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| TRN-HOR-01 | P2 | Sin horarios | Plantel de QA Primera F. | "No hay horarios de entrenamiento. Cárgalos para que los jugadores los vean en su inicio." | Plantel de QA Primera F sin horarios: "No hay horarios de entrenamiento. Cárgalos para que los jugadores los vean en su inicio." | OK |
| TRN-HOR-02 | P1 | Crear un horario | "Nuevo horario" → Martes, 18:00 a 19:30, lugar `Cancha 2` → "Guardar". | El diálogo dice "Se repite todas las semanas. Los jugadores reciben un aviso." Aviso "Horario creado". En la lista: "Martes de 18:00 a 19:30" y "Cancha 2". Debajo, "Próximas dos semanas" con los dos martes ("Martes 13/10 · 18:00–19:30"…), cada uno con "Suspender". | El diálogo "Nuevo horario" dice "Se repite todas las semanas. Los jugadores reciben un aviso." (día precargado: Martes). "Horario creado"; la lista muestra "Martes de 18:00 a 19:30" · "Cancha 2" y "Próximas dos semanas" con "Martes 13/10 · 18:00–19:30" y "Martes 20/10 · 18:00–19:30", cada uno con "Suspender". | OK |
| TRN-HOR-03 | P1 | Aviso del horario nuevo | Entrar como Tamara y como Teresa. | Tamara: "Nuevo horario de entrenamiento: QA Primera F". Teresa: uno solo (por ella y por Lucía; uno por destinatario). Enlazan a Inicio (`/`) con el icono de entrenamiento. | Tamara y Teresa reciben "Nuevo horario de entrenamiento: QA Primera F" ("QA Hockey · los martes de 18:00 a 19:30 en Cancha 2."), icono fitness_center; Teresa recibe uno solo. Tocarla lleva a Inicio (`/`). | OK |
| TRN-HOR-04 | P1 | Segundo horario y orden | Agregar Jueves 18:00–19:30 y Lunes 17:00–18:00. | La lista queda ordenada con el lunes primero (Lunes, Martes, Jueves). Las próximas dos semanas, por fecha. | Jueves 18:00–19:30 y Lunes 17:00–18:00 creados: la lista queda Lunes, Martes, Jueves y las próximas dos semanas por fecha (Lunes 12/10, Martes 13/10, Jueves 15/10, Lunes 19/10…). | OK |
| TRN-HOR-05 | P1 | Fin anterior al inicio | Desde 19:00, hasta 18:00. | "Tiene que ser después del inicio". Iguales: el mismo error. | 19:00 → 18:00: "Tiene que ser después del inicio" y no se guarda. Con 19:00 → 19:00: el mismo error. | OK |
| TRN-HOR-06 | P2 | Campos obligatorios y lugar largo | Vaciar las horas; lugar de 201 caracteres. | "Indica la hora"; error de lugar ("El lugar es demasiado largo."). | Horas vacías: "Indica la hora" en las dos. El lugar tiene `maxlength=200` (no se pueden escribir más); forzando 201 caracteres: "Como máximo 200 caracteres" (otro texto que el esperado, mismo efecto). | OK |
| TRN-HOR-07 | P1 | Editar | Menú (⋮) "Opciones del Martes de 18:00 a 19:30" → "Editar" → 18:30 a 20:00 → "Guardar". | Aviso "Horario actualizado"; la lista y las próximas fechas cambian. Los jugadores reciben "Cambió el horario de entrenamiento: QA Primera F". | El menú "Opciones del Martes de 18:00 a 19:30" tiene Editar y Quitar. "Editar horario" precargado; 18:30 a 20:00 → "Horario actualizado", la lista y las fechas pasan a 18:30–20:00. Tamara y Teresa reciben "Cambió el horario de entrenamiento: QA Primera F" ("…los martes de 18:30 a 20:00 en Cancha 2."). | OK |
| TRN-HOR-08 | P2 | Editar sin cambios no avisa | "Editar" y "Guardar" sin tocar nada. | Ningún jugador recibe un aviso. | "Editar" → "Guardar" sin cambios: "Horario actualizado" y ningún jugador recibe aviso. | OK |
| TRN-HOR-09 | P1 | Quitar | Menú del Lunes → "Quitar". | Confirmación "Quitar el horario": "Lunes de 17:00 a 18:00: se avisará a los jugadores que ya no se entrena ese día." Aviso "Horario quitado". Los jugadores reciben "Se quitó un horario de entrenamiento: QA Primera F". | "Quitar el horario": "Lunes de 17:00 a 18:00: se avisará a los jugadores que ya no se entrena ese día." (foco en Cancelar). "Horario quitado". Los jugadores reciben "Se quitó un horario de entrenamiento: QA Primera F" ("…ya no se entrena los lunes de 17:00 a 18:00."). | OK |
| TRN-HOR-10 | P2 | Cambiar el día descarta las suspensiones | Suspender el próximo jueves (TRN-SUS-01) y luego editar el horario del jueves para que sea el viernes. | Desaparece la suspensión del jueves (ya no corresponde). Los viernes aparecen sin suspender. | Con el jueves 15/10 suspendido ("Lluvia"), editar el horario a Viernes: desaparece la suspensión y aparecen Viernes 16/10 y 23/10 sin suspender. (Después se volvió a Jueves y se suspendió de nuevo el 15/10 para las pruebas siguientes.) | OK |
| TRN-HOR-11 | P1 | Quien no entrena no gestiona | Plantel de otra categoría: no accesible (ENT-PLA-08). | No hay forma de llegar a los horarios de una categoría que no entrena. | Iván (no entrena) no tiene "Mis categorías" en la navegación; por URL al plantel de QA Primera F: "Solo quien entrena esta categoría puede ver su plantel." y no se muestran los horarios. | OK |
| TRN-HOR-12 | P2 | Admin | El Admin, ¿desde dónde gestiona los horarios? | Solo desde el plantel (que exige entrenar). Anotar como observación si el Admin no tiene pantalla propia. | El Admin no tiene pantalla propia de horarios: el detalle del deporte no los muestra (el menú de la categoría solo tiene Editar, Asignar entrenador y Desactivar) y el plantel de una categoría que no entrena dice "Solo quien entrena esta categoría puede ver su plantel.". La API le permitiría gestionarlos, pero desde la app no puede. | Falla |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| TRN-HOR-12 | Media | Un Admin que no entrena la categoría no puede ver ni gestionar los horarios desde la app: no hay sección de entrenamientos en el detalle del deporte y el plantel exige entrenar. Misma limitación que la citación de partidos (PAR-EDI-09). | Como `qa-admin`, abrir Deportes → QA Hockey (no hay horarios) y la URL del plantel de QA Primera F ("Solo quien entrena esta categoría puede ver su plantel."). |
