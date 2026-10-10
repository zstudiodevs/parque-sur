# Mis categorías (panel del entrenador)

**Objetivo:** demostrar que quien entrena ve un resumen de sus categorías vigentes, con los mismos conteos que el
detalle del deporte (inscriptos activos y pendientes), agrupadas por deporte, y que puede abrir el plantel de cada una.
Quien no entrena no ve esta sección.

**Alcance:** `/coach`.
**Precondiciones:** Elena asignada a QA Sub 14 F (Principal) y QA Primera F (Ayudante); inscripciones aprobadas.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ENT-MIS-01 | P1 | Resumen | `qa-entrenador` → Mis categorías. | Tarjetas: "Inscriptos activos" = 4 (Mía en Sub 14 F; Teresa, Tamara y Lucía en Primera F), "Pendientes de aprobar" = 0 ("Solicitudes que todavía revisa la administración"), "Categorías" = 2. | | |
| ENT-MIS-02 | P1 | Por deporte | Sección "QA Hockey". | "4 inscriptos" y una barra por categoría: QA Sub 14 F (1) y QA Primera F (3), con el detalle de edades, rol (Principal / Ayudante) y los pendientes. | | |
| ENT-MIS-03 | P1 | Abrir el plantel | Tocar la barra de QA Sub 14 F. | Abre `/coach/categories/{id}` (Plantel). | | |
| ENT-MIS-04 | P1 | Pendientes | Teresa pide una inscripción nueva a QA Sub 14 F para un menor nuevo (por ejemplo, "Clara Nueva", 12 años). | "Pendientes de aprobar" = 1 y la barra lo muestra como detalle. | | |
| ENT-MIS-05 | P1 | Sin asignaciones | `qa-individual` abre `/coach` (escribiendo la URL). | "No tienes categorías asignadas. Si entrenas en el club, pide a la administración que te asigne a tus categorías." | | |
| ENT-MIS-06 | P2 | Aterriza en Mis categorías | Login de Elena (no es Admin). | Entra directo a `/coach` (ver AUT-LOG-06). | | |
| ENT-MIS-07 | P2 | Un Admin que entrena | Asignar a `qa-admin` como entrenadora (requiere que sea socia: alta en ventanilla con QA Bonificado). Login. | Aterriza en el Panel (Admin primero); la navegación tiene Administración, Entrenador y Mi cuenta. Opcional: quitar la asignación al terminar. | | |
| ENT-MIS-08 | P2 | Las suspendidas no cuentan | Suspender la afiliación de Teresa. Reactivarla al terminar. | Los inscriptos activos bajan (Teresa, Tamara, Lucía y Mía son de esa afiliación): 0. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
