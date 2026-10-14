# Mis categorías (panel del entrenador)

**Objetivo:** demostrar que quien entrena ve un resumen de sus categorías vigentes, con los mismos conteos que el
detalle del deporte (inscriptos activos y pendientes), agrupadas por deporte, y que puede abrir el plantel de cada una.
Quien no entrena no ve esta sección.

**Alcance:** `/coach`.
**Precondiciones:** Elena asignada a QA Sub 14 F (Principal) y QA Primera F (Ayudante); inscripciones aprobadas.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ENT-MIS-01 | P1 | Resumen | `qa-entrenador` → Mis categorías. | Tarjetas: "Inscriptos activos" = 4 (Mía en Sub 14 F; Teresa, Tamara y Lucía en Primera F), "Pendientes de aprobar" = 0 ("Solicitudes que todavía revisa la administración"), "Categorías" = 2. | "Inscriptos activos 4" ("En 1 deporte"), "Pendientes de aprobar 0" ("Solicitudes que todavía revisa la administración"), "Categorías 2". | OK |
| ENT-MIS-02 | P1 | Por deporte | Sección "QA Hockey". | "4 inscriptos" y una barra por categoría: QA Sub 14 F (1) y QA Primera F (3), con el detalle de edades, rol (Principal / Ayudante) y los pendientes. | Sección "QA Hockey" con "4 inscriptos" y barras: QA Sub 14 F · Femenina 1 ("De 11 a 14 años · Principal") y QA Primera F · Femenina 3 ("15 años o más · Ayudante"). | OK |
| ENT-MIS-03 | P1 | Abrir el plantel | Tocar la barra de QA Sub 14 F. | Abre `/coach/categories/{id}` (Plantel). | La barra enlaza a /coach/categories/{id} (Plantel). | OK |
| ENT-MIS-04 | P1 | Pendientes | Teresa pide una inscripción nueva a QA Sub 14 F para un menor nuevo (por ejemplo, "Clara Nueva", 12 años). | "Pendientes de aprobar" = 1 y la barra lo muestra como detalle. | Con la inscripción pendiente de Clara Nueva (12): "Pendientes de aprobar 1" y en la barra "· 1 pendiente de aprobar". | OK |
| ENT-MIS-05 | P1 | Sin asignaciones | `qa-individual` abre `/coach` (escribiendo la URL). | "No tienes categorías asignadas. Si entrenas en el club, pide a la administración que te asigne a tus categorías." | Iván no tiene "Mis categorías" en la navegación; en /coach ve "No tienes categorías asignadas. Si entrenas en el club, pide a la administración que te asigne a tus categorías." | OK |
| ENT-MIS-06 | P2 | Aterriza en Mis categorías | Login de Elena (no es Admin). | Entra directo a `/coach` (ver AUT-LOG-06). | Elena entra directo a /coach ("Mis categorías · Parque Sur"). | OK |
| ENT-MIS-07 | P2 | Un Admin que entrena | Asignar a `qa-admin` como entrenadora (requiere que sea socia: alta en ventanilla con QA Bonificado). Login. | Aterriza en el Panel (Admin primero); la navegación tiene Administración, Entrenador y Mi cuenta. Opcional: quitar la asignación al terminar. | qa-admin, socio por ventanilla (QA Bonificado) y ayudante de QA Mini: aterriza en /admin y la navegación tiene Administración, Entrenador y Mi cuenta en ese orden. | OK |
| ENT-MIS-08 | P2 | Las suspendidas no cuentan | Suspender la afiliación de Teresa. Reactivarla al terminar. | Los inscriptos activos bajan (Teresa, Tamara, Lucía y Mía son de esa afiliación): 0. | Con Teresa suspendida: "Inscriptos activos 0" y ambas categorías con 0. Reactivada. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
