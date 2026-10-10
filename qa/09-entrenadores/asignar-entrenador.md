# Asignar y quitar entrenadores (Admin)

**Objetivo:** demostrar las reglas de las asignaciones de entrenadores:
- El Admin asigna a un socio activo (por el email de su cuenta) como entrenador principal o ayudante de una categoría
  activa, desde una fecha. Es entrenador quien tiene una asignación vigente: no es un rol.
- No se repite una asignación abierta del mismo socio a la misma categoría.
- Quitarlo deja historial (o borra la asignación, si todavía no empezaba).
- El entrenador recibe un aviso en cada caso.

**Alcance:** sección "Entrenadores" y menú de categorías de `/admin/sports/:id` (`CoachDialog`).
**Precondiciones:** `qa-entrenador` con su afiliación activa (ADM-VEN-01); `qa-sin-afiliacion` sin afiliación.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ENT-ASI-01 | P2 | Estado vacío | Abrir QA Hockey sin entrenadores. | "Todavía no hay entrenadores. Asígnalos a cada categoría; tienen que ser socios activos." | | |
| ENT-ASI-02 | P1 | Asignar desde la categoría | Menú (⋮) de QA Sub 14 F → "Asignar entrenador". Email `qa-entrenador@parquesur.test`, rol Principal, desde hoy → "Asignar". | El diálogo "Asignar entrenador" ("Tiene que ser socio activo del club…") con la categoría preseleccionada. Aviso "Entrenador asignado". En la sección: "Elena Entrenadora · QA Sub 14 F · Principal · desde el {hoy}" y su email. Bajo la categoría: "Elena Entrenadora". | | |
| ENT-ASI-03 | P1 | Asignar desde la sección como ayudante | "Asignar entrenador" (sección) → mismo email, categoría QA Primera F, rol Ayudante, desde hoy. | En la sección y en la categoría: "Elena Entrenadora (ayudante)". | | |
| ENT-ASI-04 | P1 | Aviso a la entrenadora | Entrar como `qa-entrenador`. | Notificaciones "Eres principal de QA Sub 14 F" y "Eres ayudante de QA Primera F" (o equivalentes), que llevan a `/coach`. Aparece "Mis categorías" en la navegación (tras el aviso o al recargar). | | |
| ENT-ASI-05 | P1 | Persona sin afiliación | Asignar a `qa-sin-afiliacion@parquesur.test`. | "Esa persona no es socia activa del club. Todo el personal tiene que ser socio para entrenar." | | |
| ENT-ASI-06 | P1 | Ya asignada a esa categoría | Asignar de nuevo a Elena a QA Sub 14 F. | "Esa persona ya entrena esa categoría." | | |
| ENT-ASI-07 | P2 | Email sin cuenta o mal escrito | `nadie@parquesur.test`; `abc`; vacío. | Error de cuenta inexistente; "Introduce un email válido"; "Introduce el email". Sin categoría: "Elige la categoría". Sin fecha: "Introduce la fecha". | | |
| ENT-ASI-08 | P2 | Socio con la afiliación pendiente | Asignar a `qa-rechazado` (pendiente). | Rechazado como "no es socia activa". | | |
| ENT-ASI-09 | P1 | Asignación programada | Asignar a `qa-adulto2` a QA Sub 14 M desde hoy+7. | Aparece con el badge "Programado". Adrián **no** ve todavía "Mis categorías". | | |
| ENT-ASI-10 | P1 | Quitar una asignación programada | Quitar a Adrián ("Quitar a Adrián Adulto"). | Confirmación "¿Quitar a Adrián Adulto?" con "Todavía no empezó a entrenar QA Sub 14 M: la asignación se borra." Desaparece. Adrián recibe "Terminó tu asignación en QA Sub 14 M" (anotar si llega). | | |
| ENT-ASI-11 | P1 | Quitar una asignación vigente | Asignar a Adrián a QA Primera M desde hoy y quitarlo. | Confirmación "Dejará de entrenar QA Primera M desde hoy. Queda en el historial." Desaparece de la lista (vigentes y programadas). Adrián recibe "Terminó tu asignación en QA Primera M" y pierde "Mis categorías". | | |
| ENT-ASI-12 | P2 | Volver a asignar tras quitar | Asignar otra vez a Adrián a QA Primera M. | Se permite (la anterior ya terminó). Quitarlo al terminar. | | |
| ENT-ASI-13 | P2 | Solo categorías activas | Abrir el selector de categorías del diálogo. | No incluye las categorías inactivas. En un deporte inactivo no se ofrece "Asignar entrenador". | | |
| ENT-ASI-14 | P2 | Fecha "desde" en el pasado | Asignar desde hace 10 días. | Anotar si se permite. Se espera que se acepte y quede vigente. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
