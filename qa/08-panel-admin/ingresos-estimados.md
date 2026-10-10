# Panel: "Ingresos estimados"

**Objetivo:** demostrar que el ingreso mensual estimado es la suma de las cuotas mensuales de las afiliaciones
activas, cada una con su plan más los aranceles de las inscripciones activas, con los montos vigentes hoy. Además, que
su desglose por plan y por deporte cuadra con el total y coincide con la cuota que ve cada socio.

**Alcance:** sección "Ingresos estimados" de `/admin`.
**Precondiciones:** punto de control A.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAN-ING-01 | P1 | Total | Panel en el punto A. | "Ingreso mensual estimado" = **$ 170.000**, con el hint "Cuota social $ 55.000 · Aranceles $ 115.000". Cálculo: planes 35.000 + 20.000 + 0 + 0; aranceles 7 × 15.000 (QA Hockey) + 10.000 (QA Básquet). | | |
| PAN-ING-02 | P1 | Por plan | Panel "Por plan". | QA Familiar $ 35.000 ("1 afiliación × $ 35.000"), QA Individual $ 20.000, QA Bonificado $ 0 ("2 afiliaciones × $ 0"). Mayor subtotal primero; cada barra enlaza al plan. | | |
| PAN-ING-03 | P1 | Por deporte | Panel "Por deporte". | QA Hockey $ 105.000 ("7 inscripciones × $ 15.000"), QA Básquet $ 10.000 ("1 inscripción × $ 10.000"). Enlazan al deporte. | | |
| PAN-ING-04 | P1 | Cuadra con las cuotas de los socios | Comparar con Mi afiliación de Teresa ($ 125.000) e Iván ($ 45.000) y las de Elena y Paula ($ 0). | 125.000 + 45.000 + 0 + 0 = 170.000 = total del panel. | | |
| PAN-ING-05 | P1 | Las suspendidas no suman | Suspender a Iván. | El total baja $ 45.000 (a $ 125.000). Reactivar. | | |
| PAN-ING-06 | P2 | Las pendientes no suman | Con la afiliación pendiente de Rodrigo y las inscripciones pendientes. | No aparecen en el total. | | |
| PAN-ING-07 | P2 | Montos vigentes, no los futuros | Con los programados de QA Hockey ($ 18.000) y QA Familiar ($ 40.000). | Se usan $ 15.000 y $ 35.000. | | |
| PAN-ING-08 | P2 | Un cambio de arancel vigente | Crear un deporte o plan descartable con una cuota desde hoy y una afiliación que lo use. | El total refleja el monto vigente hoy. | | |
| PAN-ING-09 | P3 | Formato de los montos | Revisar las cifras grandes. | Pesos sin decimales; desde el millón, abreviado ("$ 1,2 M"). | | |
| PAN-ING-10 | P3 | Aclaración | Leer la nota de la sección. | "Lo que suman por mes las afiliaciones activas con las cuotas y aranceles vigentes hoy. No refleja pagos." | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
