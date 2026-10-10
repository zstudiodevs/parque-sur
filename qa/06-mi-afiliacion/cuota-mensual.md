# Cuota mensual de la afiliación

**Objetivo:** demostrar que la cuota mensual que ve el socio es la cuota vigente del plan más el arancel vigente de
cada inscripción **activa**. Las pendientes, rechazadas, suspendidas y dadas de baja no suman, y el desglose cuadra
con el total.

**Alcance:** resumen de `/membership` (`<app-fee-breakdown>`) y la "Cuota mensual" del detalle de afiliación del Admin.
**Precondiciones:** datos del elenco con las inscripciones aprobadas (07).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| AFI-CUO-01 | P1 | Solo el plan | `qa-titular` con la afiliación activa y sin inscripciones aprobadas. | Cuota mensual $ 35.000, sin desglose de deportes. | | |
| AFI-CUO-02 | P1 | Las pendientes no suman | Teresa con las 6 inscripciones pendientes (AFI-INS-06). | Sigue en $ 35.000. | | |
| AFI-CUO-03 | P1 | Plan + aranceles activos | Aprobar las 6 inscripciones de QA Hockey del grupo (ADM-INS-01). Ver Mi afiliación. | Total = 35.000 + 6 × 15.000 = **$ 125.000**. El desglose muestra la cuota social del plan, una línea por inscripción activa ("QA Hockey · Sofía $ 15.000"…) y el total igual a la suma. | | |
| AFI-CUO-04 | P1 | Iván: dos deportes | Ver Mi afiliación de `qa-individual`. | 20.000 + 15.000 + 10.000 = **$ 45.000**. | | |
| AFI-CUO-05 | P1 | Lo mismo en la vista del Admin | Abrir el detalle de las dos afiliaciones como Admin. | La "Cuota mensual" y el desglose coinciden con lo que ve el socio. | | |
| AFI-CUO-06 | P2 | Una baja resta | Dar de baja una inscripción activa (AFI-INS-09). | El total baja el arancel de ese deporte en el momento. | | |
| AFI-CUO-07 | P2 | Una suspensión resta | Suspender la afiliación de Iván (ADM-CIC-02) y mirar la cuota del detalle. | Las inscripciones suspendidas no suman: queda solo el plan ($ 20.000). Al reactivarla vuelve a $ 45.000. | | |
| AFI-CUO-08 | P2 | Cambio futuro de cuota | Con la cuota programada de QA Familiar ($ 40.000 desde hoy+30). | Hoy se sigue viendo $ 35.000 como cuota del plan. | | |
| AFI-CUO-09 | P3 | Plan con cuota 0 | Ver Mi afiliación de `qa-entrenador` (QA Bonificado). | "$ 0". | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
