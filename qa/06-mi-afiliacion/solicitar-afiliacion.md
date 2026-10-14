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
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| AFI-SOL-01 | P1 | Pantalla sin afiliación | `qa-sin-afiliacion` → Mi afiliación. | Texto "Para practicar deportes en el club tienes que ser socio. Elige un plan…". Tarjetas de QA Individual ($ 20.000 / mes) y QA Familiar ($ 35.000 / mes, con su descripción y el badge del tipo). No aparece QA Bonificado. | Texto "Para practicar deportes en el club tienes que ser socio. Elige un plan…" y las tarjetas QA Individual ($ 20.000 / mes) y QA Familiar (badge "Grupo familiar", descripción, $ 35.000 / mes). No aparece QA Bonificado. | OK |
| AFI-SOL-02 | P1 | Pedir el plan familiar | `qa-titular` → QA Familiar → "Solicitar". | Confirmación "¿Solicitar el plan QA Familiar?" que menciona la cuota y que "quedará pendiente hasta que el club la apruebe". Al confirmar: el aviso "Solicitud en revisión", estado "Pendiente", cuota $ 35.000, número de socio sin asignar, "Solicitada {hoy}", Teresa como Titular (Pendiente) y el botón "Retirar solicitud". | Confirmación "¿Solicitar el plan QA Familiar?" ("Tu solicitud por $ 35.000 al mes quedará pendiente hasta que el club la apruebe."); aviso "Solicitud enviada". "Solicitud en revisión", estado Pendiente, cuota $ 35.000, número de socio "—", "Solicitada 11/10/2026", Teresa como Titular (Pendiente), botones "Sumar" y "Retirar solicitud". | OK |
| AFI-SOL-03 | P1 | Pedir el plan individual | `qa-individual` → QA Individual. `qa-rechazado` → QA Individual. | Las dos quedan pendientes. La sección se llama "Mis deportes" (no "Grupo familiar"). | Iván y Rodrigo quedan pendientes con QA Individual; la sección se llama "Mis deportes". Observación: el aviso dice "Mientras tanto puedes completar tu grupo." también en un plan individual. | OK |
| AFI-SOL-04 | P1 | Menor de 18 y plan familiar | `qa-teen` (16 años) → Mi afiliación. | El botón "Solicitar" de QA Familiar está deshabilitado con el texto "El titular de un grupo familiar debe ser mayor de 18 años." QA Individual se puede pedir. **No pedirlo** (Tamara se sumará al grupo de Teresa). | Tamara (16): QA Familiar con "Solicitar" deshabilitado y "El titular de un grupo familiar debe ser mayor de 18 años."; QA Individual habilitado (no se pidió). | OK |
| AFI-SOL-05 | P1 | Retirar la solicitud | `qa-sin-afiliacion` pide QA Individual → "Retirar solicitud". | Confirmación "¿Retirar la solicitud?" ("El club dejará de revisarla…", botón "Retirar"). Al confirmar, vuelve a la oferta de planes. | "¿Retirar la solicitud?" ("El club dejará de revisarla. Puedes volver a solicitar cuando quieras."); aviso "Solicitud retirada" y vuelve la oferta de planes. | OK |
| AFI-SOL-06 | P1 | Ver el motivo del rechazo | Después de ADM-APR (rechazo de `qa-rechazado` con el motivo "Falta el apto físico"), entrar como `qa-rechazado`. | Alerta: "El club rechazó tu solicitud del plan QA Individual: «Falta el apto físico». Puedes volver a solicitar." Debajo, los planes. | Alerta con el motivo, pero con espacios de más: "El club rechazó tu solicitud del plan QA Individual : «Falta el apto físico» . Puedes volver a solicitar." (espacio antes de ":" y antes de "."). | Falla |
| AFI-SOL-07 | P1 | Volver a pedir tras el rechazo | `qa-rechazado` pide QA Individual de nuevo. | Queda pendiente; ya no se muestra el rechazo. | Rodrigo vuelve a pedir QA Individual: queda en revisión y ya no se muestra el rechazo. | OK |
| AFI-SOL-08 | P1 | No dos afiliaciones vivas | `qa-adulto2` ya sumado al grupo de Teresa (AFI-GRU). Abrir su Mi afiliación. | Ve la afiliación de Teresa (no la oferta de planes): no hay forma de pedir otra. | Adrián, ya sumado al grupo, ve la afiliación de Teresa y no tiene oferta de planes ni forma de pedir otra. | OK |
| AFI-SOL-09 | P2 | Pedir mientras ya está en otro grupo | `qa-adulto2` pide un plan **antes** de que Teresa lo sume. Luego Teresa intenta sumarlo. Retirar después la solicitud de Adrián y volver a sumarlo. | Teresa recibe "Esa persona ya forma parte de una afiliación." | Con Adrián con su propia solicitud pendiente, Teresa recibe "Esa persona ya forma parte de una afiliación.". Adrián retiró y después Teresa lo sumó. | OK |
| AFI-SOL-10 | P2 | Afiliación cancelada | Después de ADM-CIC (cancelación de una afiliación descartable), su titular abre Mi afiliación. | "Tu afiliación anterior (plan) fue cancelada." y la oferta de planes. | Ejecutado en la fase 07: "Tu afiliación anterior (QA Individual) fue cancelada." y la oferta de planes (Rita). | OK |
| AFI-SOL-11 | P2 | Ver la afiliación siendo miembro, no titular | `qa-adulto2` (en el grupo de Teresa) → Mi afiliación. | Ve "El grupo lo gestiona Teresa Titular, titular de la afiliación. Tus deportes los puedes gestionar tú." No ve "Sumar" ni "Retirar solicitud". | Adrián ve "El grupo lo gestiona Teresa Titular, titular de la afiliación. Tus deportes los puedes gestionar tú.", sin "Sumar" ni "Retirar solicitud". | OK |
| AFI-SOL-12 | P3 | Plan desactivado mientras se mira | Con la oferta abierta en una ventana, desactivar QA Individual en otra (Admin) y pedir el plan. | Error "Ese plan no está disponible." Reactivar el plan después. | Con la oferta abierta, se desactivó QA Individual desde otra pestaña (Admin). Al solicitar: aviso "Ese plan no está disponible.". La lista no se refresca sola (el plan sigue visible). El plan se reactivó. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| AFI-SOL-06 | Baja | El mensaje de rechazo tiene espacios de más: "…del plan QA Individual : «Falta el apto físico» . Puedes volver a solicitar." | Rechazar una solicitud con motivo y abrir Mi afiliación como ese socio. Probable causa: saltos de línea entre los nodos del template dentro de la alerta. |
| AFI-SOL-03 | Baja | En un plan individual pendiente el aviso dice "Mientras tanto puedes completar tu grupo.", que no aplica. | Pedir QA Individual y mirar Mi afiliación. |
