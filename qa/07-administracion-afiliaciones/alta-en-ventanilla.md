# Alta en ventanilla

**Objetivo:** demostrar que el Admin da de alta una afiliación para una persona ya registrada y que esa afiliación
**nace aprobada**, con su número de socio, incluso con planes no públicos. Las mismas reglas: una sola afiliación viva
por persona.

**Alcance:** "Nueva afiliación" en `/admin/memberships` (`NewMembershipDialog`).
**Precondiciones:** `qa-entrenador` y `qa-recupero` registradas y sin afiliación.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ADM-VEN-01 | P1 | Alta con un plan no público | "Nueva afiliación" → email `qa-entrenador@parquesur.test`, plan "QA Bonificado · $ 0 (solo personal)" → "Crear y aprobar". | El diálogo dice "Queda aprobada al instante. La persona tiene que estar registrada." Se abre o se lista la afiliación "Activa", con Elena y su número de socio, cuota $ 0. | "Queda aprobada al instante. La persona tiene que estar registrada." Se abre la afiliación de Elena, Activa, N.º 10, cuota $ 0. **Las fechas se ven como 12/10/2026** aunque en Argentina era el 11/10 a las 22:36 (ver hallazgo). | OK |
| ADM-VEN-02 | P1 | Aviso a la persona | Entrar como `qa-entrenador`. | Notificación "Ya eres socio de Parque Sur" ("Tu afiliación al plan QA Bonificado está activa."). Mi afiliación la muestra activa. | Elena recibe "Ya eres socio de Parque Sur" ("Tu afiliación al plan QA Bonificado está activa.") y Mi afiliación la muestra activa. | OK |
| ADM-VEN-03 | P1 | Alta descartable para pruebas de ciclo de vida | "Nueva afiliación" para `qa-recupero` con QA Individual. Inscribirla luego desde el detalle a QA Hockey → QA Primera F. | Activa al instante; la inscripción del Admin nace "Inscripto" (activa). | Rita con QA Individual: Activa al instante. El Admin la inscribe a QA Hockey → QA Primera F y nace "Inscripto". Observación: el diálogo del Admin dice igual "El club revisará la inscripción antes de confirmarla.". | OK |
| ADM-VEN-04 | P1 | Persona no registrada | Email `nadie@parquesur.test`. | "No hay ninguna cuenta con ese email. Esa persona tiene que registrarse primero." (o "No se encontró la cuenta del usuario."). | "No hay ninguna cuenta con ese email. Esa persona tiene que registrarse primero." | OK |
| ADM-VEN-05 | P1 | Persona ya en otra afiliación | Email `qa-adulto2@parquesur.test`. | "Esa persona ya forma parte de una afiliación." | qa-adulto2: "Esa persona ya forma parte de una afiliación." | OK |
| ADM-VEN-06 | P2 | Validaciones | Enviar vacío; email `abc`. | "Introduce el email", "Introduce un email válido", "Elige un plan". | Vacío: "Introduce el email" y "Elige un plan"; "abc": "Introduce un email válido". | OK |
| ADM-VEN-07 | P2 | Plan familiar para un menor de 18 | "Nueva afiliación" para una cuenta descartable de 16 años con QA Familiar. | "El titular de un grupo familiar debe ser mayor de 18 años." | Con la cuenta descartable qa-teen2 (16 años) y QA Familiar: "El titular de un grupo familiar debe ser mayor de 18 años." | OK |
| ADM-VEN-08 | P2 | Persona con solicitud pendiente | `qa-rechazado` (con su nueva solicitud pendiente, AFI-SOL-07) por ventanilla. | "Esa persona ya forma parte de una afiliación." (la pendiente es viva). | Rodrigo con su solicitud pendiente: "Esa persona ya forma parte de una afiliación." | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| ADM-VEN-01 | Media | Las fechas de afiliaciones e inscripciones se muestran en UTC: entre las 21:00 y las 00:00 de Argentina aparece el día siguiente. Ejemplo: alta del 11/10 a las 22:36 (Argentina) que se ve como "Solicitada 12/10/2026", "Aprobada 12/10/2026" y "Socio desde 12/10/2026". | Hacer un alta o una solicitud después de las 21:00 (Argentina) y mirar el listado de afiliaciones, el detalle, el listado de inscripciones ("Solicitada el …") y Mi afiliación. Las notificaciones sí muestran la hora local correcta. Probable causa: se corta el ISO (`slice(0,10)`) en lugar de convertir a la fecha del club. |
| ADM-VEN-03 / ADM-INS-06 | Baja | El diálogo de inscripción del Admin dice "El club revisará la inscripción antes de confirmarla.", pero la que da de alta un Admin nace activa. | Detalle de una afiliación → menú de un miembro → "Inscribir a un deporte". |
