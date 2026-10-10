# Panel: "Evolución"

**Objetivo:** demostrar que el panel muestra:
- las altas y bajas de socios del mes en curso, comparadas con el mes anterior (flecha, signo y color según si es
  bueno o malo);
- el tiempo medio de aprobación de lo que piden los socios;
- las columnas de los últimos 6 meses.

**Alcance:** sección "Evolución" de `/admin`.
**Precondiciones:** base nueva: todo ocurre en el mes en curso, así que los meses anteriores valen 0.
**Limitación:** desde el frontend no se pueden fabricar datos de meses anteriores. La comparación con un mes anterior
distinto de cero queda **No ejecutable desde el frontend**, salvo que la ejecución se extienda a través de un cambio de
mes.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAN-EVO-01 | P1 | Altas del mes | Panel en el punto A. | "Altas este mes" = **10** (socios aprobados este mes). Hint "4 afiliaciones y 8 inscripciones aprobadas". Variación "+10 vs {mes anterior}" en color positivo (subir es bueno). | | |
| PAN-EVO-02 | P1 | Bajas del mes | Después de ADM-MIE-05 (quitar a `qa-extra`, que había sido aprobado) y ADM-CIC-08 (cancelar a `qa-recupero`). | "Bajas este mes" cuenta a los socios que dejaron el club y **habían sido aprobados**. Variación en color de error (subir es malo). | | |
| PAN-EVO-03 | P2 | Las bajas de quien nunca fue socio no cuentan | Rechazar un miembro pendiente (ADM-MIE-02) y retirar una solicitud (AFI-SOL-05). | "Bajas este mes" no cambia. | | |
| PAN-EVO-04 | P1 | Tiempo medio de aprobación | Punto A. | "Tiempo medio de aprobación" en formato duración ("Menos de 1 h", "5 h", "2,5 días"). Hint "De afiliaciones; inscripciones: X · últimos 90 días". Solo cuenta lo que pidieron los socios: las altas en ventanilla y las del Admin no cuentan. | | |
| PAN-EVO-05 | P2 | Sin aprobaciones | Base recién creada. | Sin dato ("—" o equivalente) y el hint "…sin inscripciones…". | | |
| PAN-EVO-06 | P1 | Columnas de 6 meses | Paneles "Altas por mes" y "Bajas por mes". | 6 columnas, del mes más antiguo al actual, con su etiqueta corta en español ("may", "jun"…). El mes en curso en color de acento y los anteriores atenuados; la cifra encima y un tooltip con el detalle. | | |
| PAN-EVO-07 | P3 | Cambio de mes | Si la ejecución pasa de un mes a otro, revisar el panel el día 1. | Las altas y bajas "de este mes" vuelven a contar desde 0; el mes anterior queda como referencia. Considerar la medianoche del club (Argentina). | | |
| PAN-EVO-08 | P3 | Comparación con un mes anterior con datos | Mes anterior con altas. | **No ejecutable desde el frontend** sin historia previa. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
