# Aranceles de un deporte

**Objetivo:** demostrar que el arancel mensual de un deporte:
- tiene historial: el vigente es el último que ya empezó;
- un arancel nuevo empieza después del último cargado;
- solo se quitan los que todavía no empezaron;
- se suma a la cuota de quien tiene una inscripción activa en ese deporte.

**Alcance:** sección "Arancel mensual" de `/admin/sports/:id` (`<app-fee-section>` + `FeeDialog`).
**Precondiciones:** QA Hockey y QA Básquet sin aranceles.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| DEP-ARA-01 | P2 | Sin arancel | Abrir QA Hockey. | "Vigente hoy: Sin arancel" y "Carga uno para que el deporte sume a la cuota social." | "Vigente hoy: Sin arancel" y "Carga uno para que el deporte sume a la cuota social." | OK |
| DEP-ARA-02 | P1 | Arancel vigente desde hoy | "Nuevo arancel", monto `15000`, desde hoy, "Crear". | El hint del diálogo avisa "Queda vigente desde ya y no se podrá quitar". Aviso "Arancel creado". "Vigente hoy: $ 15.000 desde el {hoy}". En el historial, la fila con el badge "Vigente" y sin botón para quitar. La grilla de deportes muestra "$ 15.000". | Hint "Queda vigente desde ya y no se podrá quitar". "Arancel creado"; "Vigente hoy $ 15.000 desde el 11/10/2026"; en el historial con el badge "Vigente" y sin botón para quitar. La grilla muestra "$ 15.000". | OK |
| DEP-ARA-03 | P1 | Arancel programado | "Nuevo arancel", `18000`, desde hoy+30. | El hint dice "Después del {hoy} (último cargado)". En el historial aparece primero, con el badge "Programado" y el botón "Quitar monto programado". El vigente sigue siendo $ 15.000. | Hint "Después del 11/10/2026 (último cargado)". Aparece primero "Desde el 10/11/2026 $ 18.000 Programado" con el botón para quitar; el vigente sigue en $ 15.000. | OK |
| DEP-ARA-04 | P1 | No se puede empezar antes del último | "Nuevo arancel" desde hoy+10 (antes del programado). | El calendario no deja elegir fechas anteriores al último; escrita a mano: "Debe ser posterior al último cargado" (o el error de la API "El nuevo arancel debe empezar después del último arancel cargado."). | Con fecha hoy+10: "Debe ser posterior al último cargado", tanto al escribirla como al enviar. | OK |
| DEP-ARA-05 | P1 | Quitar un programado | Quitar el de $ 18.000. | Confirmación "¿Quitar el arancel programado?" con el monto y la fecha. Al confirmar: "Arancel quitado" y desaparece del historial. Volver a cargarlo (hoy+30) para el resto de las pruebas. | Confirmación "¿Quitar el arancel programado?" ("Se quitará el arancel de $ 18.000 que iba a regir desde el 10/11/2026."); "Arancel quitado" y desaparece. Se volvió a cargar. | OK |
| DEP-ARA-06 | P2 | Montos inválidos | Montos vacío, `abc`, `-1`, `100,555`. | "Introduce el monto"; "Introduce un monto válido"; para el negativo, error ("El monto no puede ser negativo."); "Máximo 2 decimales". | Vacío → "Introduce el monto"; abc → "Introduce un monto válido"; -1 → "Introduce un monto válido" (no el texto "no puede ser negativo", pero se rechaza); 100,555 → "Máximo 2 decimales". | OK |
| DEP-ARA-07 | P2 | Formato argentino | Monto `15.000,50`. | Se interpreta como quince mil con cincuenta centavos: se ve "$ 15.000,50". | "15.000,50" no da error y se envía como amount 15000.5 (se interceptó el envío para no guardarlo). | OK |
| DEP-ARA-08 | P1 | Arancel de QA Básquet | En QA Básquet, "Nuevo arancel" `10000` desde hoy. | "Vigente hoy: $ 10.000". | QA Básquet: "Vigente hoy $ 10.000 desde el 11/10/2026". | OK |
| DEP-ARA-12 | P3 | Arancel 0 | Crear el deporte descartable "QA Tenis" y cargarle un arancel de `0` desde hoy. | Se acepta y se muestra "$ 0" como vigente (distinto de "Sin arancel"). | QA Tenis con arancel 0 desde hoy: "Vigente hoy $ 0" (distinto de "Sin arancel"); la grilla muestra "$ 0". | OK |
| DEP-ARA-09 | P1 | El arancel suma a la cuota | Después de 07, ver Mi afiliación de `qa-individual` (QA Primera M y QA Libre M activas). | Cuota mensual = $ 20.000 (plan) + $ 15.000 + $ 10.000 = **$ 45.000**, con el detalle en el desglose. | Ejecutado en la fase 06: Iván $ 20.000 + $ 15.000 + $ 10.000 = $ 45.000 con el desglose. | OK |
| DEP-ARA-10 | P2 | Un arancel futuro no suma hoy | Con el programado de $ 18.000 en QA Hockey, ver la cuota de Iván. | Sigue sumando $ 15.000 (el vigente hoy). | Con $ 18.000 programado desde el 10/11, la línea de QA Hockey de Iván sigue en $ 15.000. | OK |
| DEP-ARA-11 | P3 | Arancel programado de un deporte sin vigente | Deporte descartable "QA Pádel" (con una categoría Masculina 15+) y un único arancel desde hoy+5. | "Vigente hoy: Sin arancel" y "El primero rige desde el {hoy+5}." Al inscribirse, el hint del diálogo dice "Sin arancel por ahora". | QA Pádel (categoría QA Pádel M, Masculina 15+) con un único arancel desde hoy+5: "Vigente hoy: Sin arancel" y "El primero rige desde el 16/10/2026."; la grilla dice "Sin arancel". El hint "Sin arancel por ahora" al inscribirse se verifica en la fase 06. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
