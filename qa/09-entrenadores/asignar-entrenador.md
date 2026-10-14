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
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ENT-ASI-01 | P2 | Estado vacío | Abrir QA Hockey sin entrenadores. | "Todavía no hay entrenadores. Asígnalos a cada categoría; tienen que ser socios activos." | "Todavía no hay entrenadores. Asígnalos a cada categoría; tienen que ser socios activos." | OK |
| ENT-ASI-02 | P1 | Asignar desde la categoría | Menú (⋮) de QA Sub 14 F → "Asignar entrenador". Email `qa-entrenador@parquesur.test`, rol Principal, desde hoy → "Asignar". | El diálogo "Asignar entrenador" ("Tiene que ser socio activo del club…") con la categoría preseleccionada. Aviso "Entrenador asignado". En la sección: "Elena Entrenadora · QA Sub 14 F · Principal · desde el {hoy}" y su email. Bajo la categoría: "Elena Entrenadora". | Diálogo "Asignar entrenador" ("Tiene que ser socio activo del club. Escribe el email con el que se registró.") con la categoría preseleccionada, rol Principal y desde hoy (11/10/2026). "Entrenador asignado"; sección: "Elena Entrenadora · QA Sub 14 F · Principal · desde el 11/10/2026" con su email; bajo la categoría: "Elena Entrenadora". | OK |
| ENT-ASI-03 | P1 | Asignar desde la sección como ayudante | "Asignar entrenador" (sección) → mismo email, categoría QA Primera F, rol Ayudante, desde hoy. | En la sección y en la categoría: "Elena Entrenadora (ayudante)". | Desde la sección, QA Primera F como Ayudante: aparece en la sección y bajo la categoría como "Elena Entrenadora (ayudante)". | OK |
| ENT-ASI-04 | P1 | Aviso a la entrenadora | Entrar como `qa-entrenador`. | Notificaciones "Eres principal de QA Sub 14 F" y "Eres ayudante de QA Primera F" (o equivalentes), que llevan a `/coach`. Aparece "Mis categorías" en la navegación (tras el aviso o al recargar). | Elena recibe "Eres entrenador principal de QA Sub 14 F" y "Eres ayudante de QA Primera F" ("Te asignaron como … (QA Hockey) desde el 11/10/2026."); llevan a /coach. Navegación con "Mis categorías". (El texto no concuerda en género: "entrenador" para Elena.) | OK |
| ENT-ASI-05 | P1 | Persona sin afiliación | Asignar a `qa-sin-afiliacion@parquesur.test`. | "Esa persona no es socia activa del club. Todo el personal tiene que ser socio para entrenar." | "Esa persona no es socia activa del club. Todo el personal tiene que ser socio para entrenar." | OK |
| ENT-ASI-06 | P1 | Ya asignada a esa categoría | Asignar de nuevo a Elena a QA Sub 14 F. | "Esa persona ya entrena esa categoría." | "Esa persona ya entrena esa categoría." | OK |
| ENT-ASI-07 | P2 | Email sin cuenta o mal escrito | `nadie@parquesur.test`; `abc`; vacío. | Error de cuenta inexistente; "Introduce un email válido"; "Introduce el email". Sin categoría: "Elige la categoría". Sin fecha: "Introduce la fecha". | nadie@: "No hay ninguna cuenta con ese email. Esa persona tiene que registrarse primero."; abc: "Introduce un email válido"; vacío: "Introduce el email", "Elige la categoría" y "Introduce la fecha". Roles: Principal / Ayudante. | OK |
| ENT-ASI-08 | P2 | Socio con la afiliación pendiente | Asignar a `qa-rechazado` (pendiente). | Rechazado como "no es socia activa". | qa-sin-afiliacion con su solicitud pendiente: "Esa persona no es socia activa del club…". (Después retiró la solicitud.) | OK |
| ENT-ASI-09 | P1 | Asignación programada | Asignar a `qa-adulto2` a QA Sub 14 M desde hoy+7. | Aparece con el badge "Programado". Adrián **no** ve todavía "Mis categorías". | Adrián en QA Sub 14 M desde el 18/10/2026: badge "Programado". Adrián no ve "Mis categorías" (sí recibe "Eres entrenador principal de QA Sub 14 M … desde el 18/10/2026."). | OK |
| ENT-ASI-10 | P1 | Quitar una asignación programada | Quitar a Adrián ("Quitar a Adrián Adulto"). | Confirmación "¿Quitar a Adrián Adulto?" con "Todavía no empezó a entrenar QA Sub 14 M: la asignación se borra." Desaparece. Adrián recibe "Terminó tu asignación en QA Sub 14 M" (anotar si llega). | "¿Quitar a Adrián Adulto?" ("Todavía no empezó a entrenar QA Sub 14 M: la asignación se borra."); "Entrenador quitado" y desaparece. Adrián recibe "Terminó tu asignación en QA Sub 14 M". | OK |
| ENT-ASI-11 | P1 | Quitar una asignación vigente | Asignar a Adrián a QA Primera M desde hoy y quitarlo. | Confirmación "Dejará de entrenar QA Primera M desde hoy. Queda en el historial." Desaparece de la lista (vigentes y programadas). Adrián recibe "Terminó tu asignación en QA Primera M" y pierde "Mis categorías". | Adrián en QA Primera M (vigente): ve "Mis categorías". Al quitarlo: "Dejará de entrenar QA Primera M desde hoy. Queda en el historial."; desaparece y pierde "Mis categorías". | OK |
| ENT-ASI-12 | P2 | Volver a asignar tras quitar | Asignar otra vez a Adrián a QA Primera M. | Se permite (la anterior ya terminó). Quitarlo al terminar. | Se lo vuelve a asignar a QA Primera M: "Entrenador asignado". Queda asignado (se usa en la fase 10). | OK |
| ENT-ASI-13 | P2 | Solo categorías activas | Abrir el selector de categorías del diálogo. | No incluye las categorías inactivas. En un deporte inactivo no se ofrece "Asignar entrenador". | El selector de categorías ofrece solo las activas (la "QA Sub 14 F" masculina inactiva no aparece). | OK |
| ENT-ASI-14 | P2 | Fecha "desde" en el pasado | Asignar desde hace 10 días. | Anotar si se permite. Se espera que se acepte y quede vigente. | Desde el 01/10/2026 (hace 10 días): se acepta y queda vigente ("desde el 01/10/2026"). | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| ENT-ASI-04 | Baja | Los textos no concuerdan en género: "Eres entrenador principal de QA Sub 14 F" para Elena, "Clara aprobado", "Rita inscripto". | Asignar como entrenadora a una socia; aprobar a una menor o inscribirla. |
