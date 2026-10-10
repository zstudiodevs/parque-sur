# Panel: "Deportes"

**Objetivo:** demostrar que el panel muestra cuántos inscriptos activos hay en total y por deporte (con los pendientes
como detalle), y qué categorías activas no tienen ningún inscripto. Todo con los mismos criterios de conteo que el
detalle del deporte.

**Alcance:** sección "Deportes" de `/admin`.
**Precondiciones:** punto de control A. Durante 04 se crearon categorías extra:
- la duplicada masculina "QA Sub 14 F", desactivada;
- "QA Mini" en QA Básquet;
- las de los deportes descartables QA Tenis y QA Pádel.

Tenerlas en cuenta en el conteo de vacías.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAN-DEP-01 | P1 | Inscriptos activos | Panel en el punto A. | "Inscriptos activos" = **8** (7 en QA Hockey + 1 en QA Básquet), con el hint "En N deportes". Al tocarla abre Inscripciones en "Todas" y "Inscripto". | | |
| PAN-DEP-02 | P1 | Barras por deporte | Panel "Inscriptos activos por deporte". | QA Hockey 7 y QA Básquet 1, con los pendientes como detalle si los hay. El de más inscriptos primero. | | |
| PAN-DEP-03 | P1 | Categorías sin inscriptos | Tarjeta y lista "Categorías sin inscriptos". | Incluye las activas sin nadie (por ejemplo "QA Básquet · QA Mini", las de QA Tenis y QA Pádel) con su género, y enlaza al deporte. **No** incluye las inactivas ni las de deportes inactivos. Hint "De N categorías activas". | | |
| PAN-DEP-04 | P2 | Todas con inscriptos | Desactivar las categorías vacías (o llenarlas). | "Todas las categorías activas tienen inscriptos." Restaurar al terminar. | | |
| PAN-DEP-05 | P2 | Coincide con el detalle del deporte | Comparar con los conteos por categoría de `/admin/sports/{QA Hockey}`. | Los mismos números (inscripciones vivas no suspendidas). | | |
| PAN-DEP-06 | P2 | Deporte inactivo con inscriptos | Desactivar QA Básquet (tiene a Iván). Reactivarlo al terminar. | Sigue apareciendo en las barras como "QA Básquet (inactivo)". | | |
| PAN-DEP-07 | P2 | Los suspendidos no cuentan | Suspender a Iván. | QA Hockey baja a 6 y QA Básquet a 0. Reactivar. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
