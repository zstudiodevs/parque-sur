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
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| DEP-CAT-01 | P2 | Estado vacío | Abrir QA Hockey sin categorías. | "Todavía no hay categorías. Crea las de cada género, y las mixtas para los más chicos." | "Todavía no hay categorías. Crea las de cada género, y las mixtas para los más chicos." | OK |
| DEP-CAT-02 | P1 | Crear las categorías del elenco | "Nueva categoría" para cada una de QA Hockey: QA Mini (Mixta, mínima vacía, máxima 10), QA Sub 14 F (Femenina, 11–14), QA Sub 14 M (Masculina, 11–14), QA Primera F (Femenina, 15–vacía), QA Primera M (Masculina, 15–vacía). En QA Básquet: QA Libre M (Masculina, 15–vacía). | Aviso "Categoría creada" por cada una. Se agrupan por género (Femeninas, Masculinas, Mixtas). Rangos legibles, por ejemplo "Hasta 10 años", "De 11 a 14 años", "15 años o más" (anotar el texto real). | Cinco "Categoría creada". Agrupadas: FEMENINAS (QA Sub 14 F "De 11 a 14 años", QA Primera F "15 años o más"), MASCULINAS (QA Sub 14 M, QA Primera M) y MIXTAS (QA Mini "Hasta 10 años"). En QA Básquet: QA Libre M "15 años o más". | OK |
| DEP-CAT-03 | P1 | Mixta con máxima mayor a 10 | Nueva categoría Mixta con máxima 11. | Error de campo "Máximo 10 en mixtas". El hint dice "Solo para menores de hasta 10 años". | Mixta con máxima 11: "Máximo 10 en mixtas"; hint "Solo para menores de hasta 10 años". | OK |
| DEP-CAT-04 | P1 | Mixta sin máxima | Nueva categoría Mixta con las dos edades vacías. | No se permite: "Máximo 10 en mixtas" (o el error de la API "Las categorías mixtas deben tener una edad máxima de 10 años o menos."). | Mixta sin máxima: "Máximo 10 en mixtas" y no se envía. | OK |
| DEP-CAT-05 | P1 | Mínima mayor que la máxima | Femenina con mínima 14 y máxima 11. | "No puede ser menor que la mínima" en la máxima. | Mínima 14 y máxima 11: "No puede ser menor que la mínima" en la máxima. | OK |
| DEP-CAT-06 | P2 | Edades inválidas | Edades −1, 100, `abc`, `10.5`. | Error de edad en el campo (rango 0–99, solo enteros). Anotar el texto. | -1, 100, abc y 10.5: "Un número entre 0 y 99". | OK |
| DEP-CAT-07 | P1 | Duplicado con el mismo nombre y género | Nueva categoría `qa sub 14 f`, Femenina. | "Este deporte ya tiene una categoría con ese nombre y género." | "qa sub 14 f" Femenina: "Este deporte ya tiene una categoría con ese nombre y género." | OK |
| DEP-CAT-08 | P2 | Mismo nombre, otro género | Nueva categoría `QA Sub 14 F`, Masculina. | Se permite (la unicidad es nombre + género). Desactivarla después para no confundir. | "QA Sub 14 F" Masculina se crea (aparece en MASCULINAS). Quedó desactivada. | OK |
| DEP-CAT-09 | P2 | Mismo nombre en otro deporte | En QA Básquet crear `QA Mini` Mixta máx. 10. | Se permite. | "QA Mini" Mixta hasta 10 en QA Básquet: se crea. | OK |
| DEP-CAT-10 | P2 | Límites del nombre | Nombres de 1, 2, 50 y 51 caracteres. | 1 → "Mínimo 2 caracteres"; 51 → "Máximo 50 caracteres". | 1 → "Mínimo 2 caracteres"; 51 → "Máximo 50 caracteres". | OK |
| DEP-CAT-11 | P1 | Editar una categoría | Menú (⋮) de QA Sub 14 M → "Editar" → máxima 15 → "Guardar". Volver a 14. | Aviso "Categoría guardada"; el rango se actualiza. | "Editar categoría" precargado (QA Sub 14 M, 11, 14). Máxima 15 → "Categoría guardada" y "De 11 a 15 años". Se volvió a 14. | OK |
| DEP-CAT-12 | P1 | Desactivar y activar | Menú de la categoría duplicada de DEP-CAT-08 → "Desactivar". | Aviso "Categoría desactivada"; queda atenuada con el badge "Inactiva". Al socio no se le ofrece en "Inscribir a un deporte". "Activar" la devuelve. | Desactivar → "Categoría desactivada", clase inactiva y badge "Inactiva" (sin confirmación). Su menú pasa a Editar / Activar (sin "Asignar entrenador"). Activar → "Categoría activada". El efecto en la inscripción del socio se verifica en la fase 06. | OK |
| DEP-CAT-13 | P2 | Editar para dejar mixta inválida | Editar QA Mini y poner máxima 12. | Error "Máximo 10 en mixtas"; no se guarda. | Editar QA Mini con máxima 12: "Máximo 10 en mixtas"; no se guarda. | OK |
| DEP-CAT-14 | P1 | Conteo de inscriptos por categoría | Después de 07 (inscripciones aprobadas), abrir QA Hockey. | Cada categoría muestra "· N inscriptos" (singular "inscripto" con 1) y "· N por aprobar" si hay pendientes. QA Primera F: 3 inscriptos (Teresa, Tamara, Lucía); QA Sub 14 F: 1 (Mía). Las inscripciones de afiliaciones suspendidas no cuentan. | Ejecutado en la fase 07: QA Sub 14 F 1 inscripto, QA Primera F 4 (Teresa, Tamara, Lucía, Rita), QA Sub 14 M 1, QA Primera M 1, QA Mini 1. Con Iván suspendido, QA Primera M queda sin inscriptos. | OK |
| DEP-CAT-15 | P2 | Entrenadores en cada categoría | Después de 09, abrir QA Hockey. | Bajo QA Sub 14 F: "Elena Entrenadora"; bajo QA Primera F: "Elena Entrenadora (ayudante)". | Ejecutado en la fase 09: bajo QA Sub 14 F "Elena Entrenadora" y bajo QA Primera F "Elena Entrenadora (ayudante)". | OK |
| DEP-CAT-16 | P2 | Desactivar una categoría con inscriptos | Desactivar QA Sub 14 M (tiene a Mateo). Reactivarla al terminar. | Se desactiva; la inscripción de Mateo se conserva (sigue visible en su afiliación). Anotar si el sistema advierte algo. | Ejecutado con QA Mini (Sofía) en lugar de QA Sub 14 M (Mateo se cambió de categoría): se desactiva sin advertencia y la inscripción de Sofía se conserva "Inscripto". Se reactivó. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
