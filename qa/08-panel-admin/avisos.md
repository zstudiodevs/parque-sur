# Panel: "Avisos"

**Objetivo:** demostrar que el panel advierte de lo que el club tiene que resolver pronto:
- **menores sin cuenta que cumplen 15** en los próximos 90 días (o ya los cumplieron): necesitan su propia cuenta;
- **inscripciones cuya categoría no admite la edad deportiva del año que viene**.

La sección solo aparece si hay algún aviso.

**Alcance:** sección "Avisos" de `/admin` (`<app-dashboard-alerts>`).
**Precondiciones:** Lucía (cumple 15 dentro de 45 días) y Sofía en QA Mini (10 años de edad deportiva este año, 11 el
que viene) activas e inscriptas.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAN-AVI-01 | P1 | Sin avisos | Antes de aprobar a la familia de Teresa. | No aparece la sección "Avisos". | | |
| PAN-AVI-02 | P1 | Menor que cumple 15 | Punto A. | Panel "Menores que cumplen 15" ("Necesitan su propia cuenta para seguir en el grupo: avísale al titular."). "Lucía Menor" enlaza a la afiliación de Teresa, con "Cumple 15 el {fecha}" y "Titular: Teresa Titular (qa-titular@parquesur.test)". | | |
| PAN-AVI-03 | P2 | Fuera del rango de 90 días | Mateo (13 años) no aparece. | Solo los que cumplen 15 dentro de 90 días. | | |
| PAN-AVI-04 | P2 | Ya cumplió 15 | Sumar como Admin (ADM-MIE-04) un menor que cumple 15 mañana y verlo al día siguiente (o, si se ejecuta en varios días, observar a Lucía después de su cumpleaños). | "Cumplió 15 el {fecha}", resaltado como vencido, primero en la lista. | | |
| PAN-AVI-05 | P1 | Categorías para el año que viene | Punto A. | Panel "Categorías para {Y+1}" ("Con la edad deportiva de {Y+1} ya no entran en su categoría actual."). "Sofía Menor" con "QA Hockey · QA Mini (Hasta 10 años)" y "Edad deportiva en {Y+1}: 11 años". Enlaza a su afiliación. | | |
| PAN-AVI-06 | P2 | Los que siguen entrando no aparecen | Mateo (QA Sub 14 M, 14 el año que viene) y Mía (13). | No aparecen. | | |
| PAN-AVI-07 | P2 | Resolver un aviso | Cambiar la categoría de Sofía a una que admita 11 años (crear "QA Sub 12 F", Femenina 11–12, si hace falta) con ADM-INS-07. | Sofía desaparece de "Categorías para {Y+1}". | | |
| PAN-AVI-08 | P3 | Más de 20 avisos | Solo si hay más de 20 casos. | "y N más" al pie de la lista. Difícil de armar a mano: opcional. | | |
| PAN-AVI-09 | P2 | Error del bloque | Offline al cargar el Panel. | La sección aparece con el mensaje de error (falló), sin afectar al resto. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
