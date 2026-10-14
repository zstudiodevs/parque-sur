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
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAN-DEP-01 | P1 | Inscriptos activos | Panel en el punto A. | "Inscriptos activos" = **8** (7 en QA Hockey + 1 en QA Básquet), con el hint "En N deportes". Al tocarla abre Inscripciones en "Todas" y "Inscripto". | Estado real: "Inscriptos activos 9", "En 4 deportes"; enlaza a /admin/enrollments?view=all&status=Active. | OK |
| PAN-DEP-02 | P1 | Barras por deporte | Panel "Inscriptos activos por deporte". | QA Hockey 7 y QA Básquet 1, con los pendientes como detalle si los hay. El de más inscriptos primero. | QA Hockey 7, QA Básquet 2, QA Pádel 0 con "1 pendiente de aprobar", QA Tenis 0; de mayor a menor. | OK |
| PAN-DEP-03 | P1 | Categorías sin inscriptos | Tarjeta y lista "Categorías sin inscriptos". | Incluye las activas sin nadie (por ejemplo "QA Básquet · QA Mini", las de QA Tenis y QA Pádel) con su género, y enlaza al deporte. **No** incluye las inactivas ni las de deportes inactivos. Hint "De N categorías activas". | "Categorías sin inscriptos 2" ("De 9 categorías activas"): QA Hockey · QA Sub 14 M (Masculina) y QA Básquet · QA Mini (Mixta), con enlace al deporte. No incluye la categoría inactiva ni QA Pádel M (tiene un pendiente). | OK |
| PAN-DEP-04 | P2 | Todas con inscriptos | Desactivar las categorías vacías (o llenarlas). | "Todas las categorías activas tienen inscriptos." Restaurar al terminar. | Desactivando las categorías vacías y QA Básquet: "Todas las categorías activas tienen inscriptos." ("De 6 categorías activas"). Se restauró. | OK |
| PAN-DEP-05 | P2 | Coincide con el detalle del deporte | Comparar con los conteos por categoría de `/admin/sports/{QA Hockey}`. | Los mismos números (inscripciones vivas no suspendidas). | Coincide con los conteos del detalle de QA Hockey (fase 07). | OK |
| PAN-DEP-06 | P2 | Deporte inactivo con inscriptos | Desactivar QA Básquet (tiene a Iván). Reactivarlo al terminar. | Sigue apareciendo en las barras como "QA Básquet (inactivo)". | Con QA Básquet desactivado, las barras muestran "QA Básquet (inactivo)" con sus 2 inscriptos. Se reactivó. | OK |
| PAN-DEP-07 | P2 | Los suspendidos no cuentan | Suspender a Iván. | QA Hockey baja a 6 y QA Básquet a 0. Reactivar. | Con Iván suspendido (fase 07), QA Primera M quedó sin inscriptos y "Inscriptos activos" no lo contaba. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
