# Categorías de un deporte

**Objetivo:** demostrar las reglas de las categorías:
- Nombre y género no se repiten dentro del deporte, sin distinguir mayúsculas.
- Las edades son edad deportiva (la edad al 31/12), y si se dejan vacías no hay límite.
- La mínima no supera a la máxima.
- Una categoría mixta solo admite hasta 10 años.
- Las categorías se desactivan, no se borran.
- El detalle muestra cuántos inscriptos tiene cada categoría.

**Alcance:** sección "Categorías" de `/admin/sports/:id`.
**Precondiciones:** QA Hockey y QA Básquet creados (DEP-DEP).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| DEP-CAT-01 | P2 | Estado vacío | Abrir QA Hockey sin categorías. | "Todavía no hay categorías. Crea las de cada género, y las mixtas para los más chicos." | | |
| DEP-CAT-02 | P1 | Crear las categorías del elenco | "Nueva categoría" para cada una de QA Hockey: QA Mini (Mixta, mínima vacía, máxima 10), QA Sub 14 F (Femenina, 11–14), QA Sub 14 M (Masculina, 11–14), QA Primera F (Femenina, 15–vacía), QA Primera M (Masculina, 15–vacía). En QA Básquet: QA Libre M (Masculina, 15–vacía). | Aviso "Categoría creada" por cada una. Se agrupan por género (Femeninas, Masculinas, Mixtas). Rangos legibles, por ejemplo "Hasta 10 años", "De 11 a 14 años", "15 años o más" (anotar el texto real). | | |
| DEP-CAT-03 | P1 | Mixta con máxima mayor a 10 | Nueva categoría Mixta con máxima 11. | Error de campo "Máximo 10 en mixtas". El hint dice "Solo para menores de hasta 10 años". | | |
| DEP-CAT-04 | P1 | Mixta sin máxima | Nueva categoría Mixta con las dos edades vacías. | No se permite: "Máximo 10 en mixtas" (o el error de la API "Las categorías mixtas deben tener una edad máxima de 10 años o menos."). | | |
| DEP-CAT-05 | P1 | Mínima mayor que la máxima | Femenina con mínima 14 y máxima 11. | "No puede ser menor que la mínima" en la máxima. | | |
| DEP-CAT-06 | P2 | Edades inválidas | Edades −1, 100, `abc`, `10.5`. | Error de edad en el campo (rango 0–99, solo enteros). Anotar el texto. | | |
| DEP-CAT-07 | P1 | Duplicado con el mismo nombre y género | Nueva categoría `qa sub 14 f`, Femenina. | "Este deporte ya tiene una categoría con ese nombre y género." | | |
| DEP-CAT-08 | P2 | Mismo nombre, otro género | Nueva categoría `QA Sub 14 F`, Masculina. | Se permite (la unicidad es nombre + género). Desactivarla después para no confundir. | | |
| DEP-CAT-09 | P2 | Mismo nombre en otro deporte | En QA Básquet crear `QA Mini` Mixta máx. 10. | Se permite. | | |
| DEP-CAT-10 | P2 | Límites del nombre | Nombres de 1, 2, 50 y 51 caracteres. | 1 → "Mínimo 2 caracteres"; 51 → "Máximo 50 caracteres". | | |
| DEP-CAT-11 | P1 | Editar una categoría | Menú (⋮) de QA Sub 14 M → "Editar" → máxima 15 → "Guardar". Volver a 14. | Aviso "Categoría guardada"; el rango se actualiza. | | |
| DEP-CAT-12 | P1 | Desactivar y activar | Menú de la categoría duplicada de DEP-CAT-08 → "Desactivar". | Aviso "Categoría desactivada"; queda atenuada con el badge "Inactiva". Al socio no se le ofrece en "Inscribir a un deporte". "Activar" la devuelve. | | |
| DEP-CAT-13 | P2 | Editar para dejar mixta inválida | Editar QA Mini y poner máxima 12. | Error "Máximo 10 en mixtas"; no se guarda. | | |
| DEP-CAT-14 | P1 | Conteo de inscriptos por categoría | Después de 07 (inscripciones aprobadas), abrir QA Hockey. | Cada categoría muestra "· N inscriptos" (singular "inscripto" con 1) y "· N por aprobar" si hay pendientes. QA Primera F: 3 inscriptos (Teresa, Tamara, Lucía); QA Sub 14 F: 1 (Mía). Las inscripciones de afiliaciones suspendidas no cuentan. | | |
| DEP-CAT-15 | P2 | Entrenadores en cada categoría | Después de 09, abrir QA Hockey. | Bajo QA Sub 14 F: "Elena Entrenadora"; bajo QA Primera F: "Elena Entrenadora (ayudante)". | | |
| DEP-CAT-16 | P2 | Desactivar una categoría con inscriptos | Desactivar QA Sub 14 M (tiene a Mateo). Reactivarla al terminar. | Se desactiva; la inscripción de Mateo se conserva (sigue visible en su afiliación). Anotar si el sistema advierte algo. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
