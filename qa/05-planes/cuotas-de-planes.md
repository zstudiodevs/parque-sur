# Cuotas de los planes

**Objetivo:** demostrar que la cuota social de cada plan sigue las mismas reglas que los aranceles: historial, la
vigente es la última que ya empezó, solo se agregan posteriores y solo se quitan las programadas. También, que se
refleja en lo que ve el socio.

**Alcance:** sección "Cuota mensual" de `/admin/plans/:id`.
**Precondiciones:** planes creados (PLN-PLN-02).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PLN-CUO-01 | P1 | Cargar las cuotas del elenco | "Nueva cuota" desde hoy: QA Individual `20000`, QA Familiar `35000`, QA Bonificado `0`. | Aviso "Cuota creada" en cada una. "Vigente hoy" con el monto y el badge "Vigente" en el historial. La grilla de planes muestra cada cuota (QA Bonificado "$ 0"). El hint del monto dice "Cuota social mensual de cada afiliación con este plan". | | |
| PLN-CUO-02 | P1 | Cuota programada | QA Familiar: nueva cuota `40000` desde hoy+30. | Aparece "Programado" con el botón para quitar; la vigente sigue en $ 35.000; el socio sigue viendo $ 35.000. | | |
| PLN-CUO-03 | P1 | No antes de la última | Nueva cuota desde hoy+5 en QA Familiar. | "Debe ser posterior al último cargado" (o "La nueva cuota debe empezar después de la última cargada."). | | |
| PLN-CUO-04 | P1 | Quitar la programada | Quitar la de $ 40.000. | Confirmación "¿Quitar la cuota programada?" con el monto y la fecha; aviso "Cuota quitada". | | |
| PLN-CUO-05 | P2 | La vigente no se puede quitar | Revisar la fila vigente. | No tiene el botón para quitar. | | |
| PLN-CUO-06 | P2 | Montos inválidos | `-5`, `12,345`, vacío. | Errores de monto, como en DEP-ARA-06. | | |
| PLN-CUO-07 | P1 | La cuota en la afiliación | Después de 07, Mi afiliación de `qa-titular`. | La cuota social del plan es $ 35.000 (ver el desglose en [cuota mensual](../06-mi-afiliacion/cuota-mensual.md)). | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
