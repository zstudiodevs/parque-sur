# Alta en ventanilla

**Objetivo:** demostrar que el Admin da de alta una afiliación para una persona ya registrada y que esa afiliación
**nace aprobada**, con su número de socio, incluso con planes no públicos. Las mismas reglas: una sola afiliación viva
por persona.

**Alcance:** "Nueva afiliación" en `/admin/memberships` (`NewMembershipDialog`).
**Precondiciones:** `qa-entrenador` y `qa-recupero` registradas y sin afiliación.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ADM-VEN-01 | P1 | Alta con un plan no público | "Nueva afiliación" → email `qa-entrenador@parquesur.test`, plan "QA Bonificado · $ 0 (solo personal)" → "Crear y aprobar". | El diálogo dice "Queda aprobada al instante. La persona tiene que estar registrada." Se abre o se lista la afiliación "Activa", con Elena y su número de socio, cuota $ 0. | | |
| ADM-VEN-02 | P1 | Aviso a la persona | Entrar como `qa-entrenador`. | Notificación "Ya eres socio de Parque Sur" ("Tu afiliación al plan QA Bonificado está activa."). Mi afiliación la muestra activa. | | |
| ADM-VEN-03 | P1 | Alta descartable para pruebas de ciclo de vida | "Nueva afiliación" para `qa-recupero` con QA Individual. Inscribirla luego desde el detalle a QA Hockey → QA Primera F. | Activa al instante; la inscripción del Admin nace "Inscripto" (activa). | | |
| ADM-VEN-04 | P1 | Persona no registrada | Email `nadie@parquesur.test`. | "No hay ninguna cuenta con ese email. Esa persona tiene que registrarse primero." (o "No se encontró la cuenta del usuario."). | | |
| ADM-VEN-05 | P1 | Persona ya en otra afiliación | Email `qa-adulto2@parquesur.test`. | "Esa persona ya forma parte de una afiliación." | | |
| ADM-VEN-06 | P2 | Validaciones | Enviar vacío; email `abc`. | "Introduce el email", "Introduce un email válido", "Elige un plan". | | |
| ADM-VEN-07 | P2 | Plan familiar para un menor de 18 | "Nueva afiliación" para una cuenta descartable de 16 años con QA Familiar. | "El titular de un grupo familiar debe ser mayor de 18 años." | | |
| ADM-VEN-08 | P2 | Persona con solicitud pendiente | `qa-rechazado` (con su nueva solicitud pendiente, AFI-SOL-07) por ventanilla. | "Esa persona ya forma parte de una afiliación." (la pendiente es viva). | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
