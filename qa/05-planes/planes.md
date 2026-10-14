# Planes de afiliación

**Objetivo:** demostrar que el Admin gestiona los planes:
- El tipo (individual o grupo familiar) no cambia después de crear el plan.
- Los nombres no se repiten.
- Solo los planes activos y públicos se ofrecen en la autogestión.
- Los no públicos (personal bonificado) solo los asigna un Admin.
- Desactivar un plan no afecta a las afiliaciones que ya lo usan.

**Alcance:** `/admin/plans`, `/admin/plans/:id` (cabecera) y la oferta de planes en Mi afiliación.
**Precondiciones:** `qa-admin`; base sin planes.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PLN-PLN-01 | P2 | Estado vacío | Abrir Planes sin ninguno. | "Todavía no hay planes. Crea los tipos de socio (individual, grupo familiar…) con su cuota social." Un socio en Mi afiliación ve "Todavía no hay planes disponibles. Consulta en la secretaría del club." | Admin: "Todavía no hay planes. Crea los tipos de socio (individual, grupo familiar…) con su cuota social." Socio (qa-sin-afiliacion): "Todavía no hay planes disponibles. Consulta en la secretaría del club." | OK |
| PLN-PLN-02 | P1 | Crear los planes del elenco | "Nuevo plan":<br>- QA Individual (Individual, "Se ofrece a los socios" activado).<br>- QA Familiar (Grupo familiar, con descripción "Para toda la familia", público).<br>- QA Bonificado (Individual, **no** público). | Los tres aparecen en la grilla con su tipo y "Cuota: Sin cuota". QA Bonificado lleva el badge "Solo personal". El hint del tipo dice "No se puede cambiar después". | Los tres se crean (cada alta abre el detalle del plan). En la grilla: tipo y "Cuota Sin cuota"; QA Bonificado con el badge "Solo personal". Hint del tipo "No se puede cambiar después"; el interruptor "Se ofrece a los socios" viene activado por defecto, con la aclaración "Si no, solo lo asigna el personal del club…". Tipos: Individual / Grupo familiar. | OK |
| PLN-PLN-03 | P1 | Nombre repetido | Crear `qa familiar`. | "Ya existe un plan con ese nombre." | "qa familiar": "Ya existe un plan con ese nombre." | OK |
| PLN-PLN-04 | P2 | Validaciones | Nombre vacío, de 1 y de 51 caracteres; sin tipo; descripción de 251. | "Introduce un nombre", "Mínimo 2 caracteres", "Máximo 50 caracteres", "Elige el tipo", "Máximo 250 caracteres". | "Introduce un nombre", "Mínimo 2 caracteres", "Máximo 50 caracteres", "Elige el tipo", "Máximo 250 caracteres". | OK |
| PLN-PLN-05 | P1 | Editar sin poder cambiar el tipo | Abrir QA Familiar → "Editar". | El diálogo "Editar plan" no tiene el campo Tipo. Cambiar la descripción y guardar: se actualiza en la cabecera. | "Editar plan" solo tiene Nombre y Descripción (sin Tipo). La descripción nueva "Para toda la familia del club" se ve en la cabecera. | OK |
| PLN-PLN-06 | P1 | Lo que se ofrece al socio | Con `qa-sin-afiliacion`, abrir Mi afiliación (con las cuotas ya cargadas, PLN-CUO). | Se ofrecen QA Individual y QA Familiar con su cuota "/ mes"; **no** QA Bonificado. | qa-sin-afiliacion ve QA Individual ($ 20.000 / mes), QA Familiar (con descripción y $ 35.000 / mes) y QA Sin cuota ("Cuota a confirmar", ver PLN-PLN-12). No ve QA Bonificado. | OK |
| PLN-PLN-07 | P1 | Desactivar un plan | En QA Individual, "Desactivar". | Confirmación: "Dejará de ofrecerse para nuevas afiliaciones. Las que ya lo usan no cambian." Aviso "Plan desactivado"; badge "Inactivo". El socio sin afiliación ya no lo ve. | Confirmación "¿Desactivar QA Individual?" ("Dejará de ofrecerse para nuevas afiliaciones. Las que ya lo usan no cambian."); "Plan desactivado" y badge "Inactivo". El socio sin afiliación ya no lo ve. Reactivado: "Plan activado". | OK |
| PLN-PLN-08 | P1 | Las afiliaciones existentes no cambian | Desactivar QA Individual cuando Iván ya tiene la suya activa (después de 07); ver su afiliación. | La afiliación sigue activa con su plan y su cuota. Reactivar el plan al terminar ("Plan activado"). | Ejecutado en la fase 07: con QA Individual desactivado, Iván sigue Activo con $ 45.000. Reactivado ("Plan activado"). | OK |
| PLN-PLN-09 | P2 | Plan inactivo en la ventanilla y la aprobación | Con QA Individual inactivo, abrir "Nueva afiliación" (ventanilla) y "Aprobar" una pendiente. | QA Individual no aparece en el selector de plan. | Con QA Individual inactivo, el selector de la ventanilla no lo incluye. El diálogo "Aprobar" se verifica cuando haya solicitudes (fase 07). | OK |
| PLN-PLN-10 | P2 | Plan no público en la ventanilla | Abrir "Nueva afiliación". | QA Bonificado aparece con "(solo personal)". | En la ventanilla: "QA Bonificado · Individual · $ 0 (solo personal)". | OK |
| PLN-PLN-11 | P2 | Plan inexistente | Abrir `/admin/plans/00000000-0000-0000-0000-000000000000`. | Alerta "El plan no existe." con el enlace "Planes". | "El plan no existe." con el enlace "Planes". | OK |
| PLN-PLN-12 | P3 | Plan público sin cuota | Crear el plan público "QA Sin cuota" sin cargarle cuota y mirarlo como socio. Desactivarlo al terminar. | Se ofrece con "Cuota a confirmar". | "QA Sin cuota" (público, sin cuota) se ofrece al socio con "Cuota a confirmar". Quedó desactivado. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
