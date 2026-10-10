# Solicitar la afiliación (autogestión)

**Objetivo:** demostrar que una persona sin afiliación viva:
- ve los planes activos y públicos y puede pedir uno; la solicitud queda pendiente hasta que el club la apruebe;
- puede retirar su solicitud;
- si fue rechazada, ve el motivo y puede volver a pedir;
- si es menor de 18, no puede ser titular de un grupo familiar;
- no puede estar en dos afiliaciones vivas a la vez.

**Alcance:** `/membership` sin afiliación viva y con la solicitud pendiente.
**Precondiciones:** planes con cuota (05). Personas registradas.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| AFI-SOL-01 | P1 | Pantalla sin afiliación | `qa-sin-afiliacion` → Mi afiliación. | Texto "Para practicar deportes en el club tienes que ser socio. Elige un plan…". Tarjetas de QA Individual ($ 20.000 / mes) y QA Familiar ($ 35.000 / mes, con su descripción y el badge del tipo). No aparece QA Bonificado. | | |
| AFI-SOL-02 | P1 | Pedir el plan familiar | `qa-titular` → QA Familiar → "Solicitar". | Confirmación "¿Solicitar el plan QA Familiar?" que menciona la cuota y que "quedará pendiente hasta que el club la apruebe". Al confirmar: el aviso "Solicitud en revisión", estado "Pendiente", cuota $ 35.000, número de socio sin asignar, "Solicitada {hoy}", Teresa como Titular (Pendiente) y el botón "Retirar solicitud". | | |
| AFI-SOL-03 | P1 | Pedir el plan individual | `qa-individual` → QA Individual. `qa-rechazado` → QA Individual. | Las dos quedan pendientes. La sección se llama "Mis deportes" (no "Grupo familiar"). | | |
| AFI-SOL-04 | P1 | Menor de 18 y plan familiar | `qa-teen` (16 años) → Mi afiliación. | El botón "Solicitar" de QA Familiar está deshabilitado con el texto "El titular de un grupo familiar debe ser mayor de 18 años." QA Individual se puede pedir. **No pedirlo** (Tamara se sumará al grupo de Teresa). | | |
| AFI-SOL-05 | P1 | Retirar la solicitud | `qa-sin-afiliacion` pide QA Individual → "Retirar solicitud". | Confirmación "¿Retirar la solicitud?" ("El club dejará de revisarla…", botón "Retirar"). Al confirmar, vuelve a la oferta de planes. | | |
| AFI-SOL-06 | P1 | Ver el motivo del rechazo | Después de ADM-APR (rechazo de `qa-rechazado` con el motivo "Falta el apto físico"), entrar como `qa-rechazado`. | Alerta: "El club rechazó tu solicitud del plan QA Individual: «Falta el apto físico». Puedes volver a solicitar." Debajo, los planes. | | |
| AFI-SOL-07 | P1 | Volver a pedir tras el rechazo | `qa-rechazado` pide QA Individual de nuevo. | Queda pendiente; ya no se muestra el rechazo. | | |
| AFI-SOL-08 | P1 | No dos afiliaciones vivas | `qa-adulto2` ya sumado al grupo de Teresa (AFI-GRU). Abrir su Mi afiliación. | Ve la afiliación de Teresa (no la oferta de planes): no hay forma de pedir otra. | | |
| AFI-SOL-09 | P2 | Pedir mientras ya está en otro grupo | `qa-adulto2` pide un plan **antes** de que Teresa lo sume. Luego Teresa intenta sumarlo. Retirar después la solicitud de Adrián y volver a sumarlo. | Teresa recibe "Esa persona ya forma parte de una afiliación." | | |
| AFI-SOL-10 | P2 | Afiliación cancelada | Después de ADM-CIC (cancelación de una afiliación descartable), su titular abre Mi afiliación. | "Tu afiliación anterior (plan) fue cancelada." y la oferta de planes. | | |
| AFI-SOL-11 | P2 | Ver la afiliación siendo miembro, no titular | `qa-adulto2` (en el grupo de Teresa) → Mi afiliación. | Ve "El grupo lo gestiona Teresa Titular, titular de la afiliación. Tus deportes los puedes gestionar tú." No ve "Sumar" ni "Retirar solicitud". | | |
| AFI-SOL-12 | P3 | Plan desactivado mientras se mira | Con la oferta abierta en una ventana, desactivar QA Individual en otra (Admin) y pedir el plan. | Error "Ese plan no está disponible." Reactivar el plan después. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
