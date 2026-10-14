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
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAN-AVI-01 | P1 | Sin avisos | Antes de aprobar a la familia de Teresa. | No aparece la sección "Avisos". | No se capturó el panel antes de que hubiera avisos. | Bloqueado |
| PAN-AVI-02 | P1 | Menor que cumple 15 | Punto A. | Panel "Menores que cumplen 15" ("Necesitan su propia cuenta para seguir en el grupo: avísale al titular."). "Lucía Menor" enlaza a la afiliación de Teresa, con "Cumple 15 el {fecha}" y "Titular: Teresa Titular (qa-titular@parquesur.test)". | "Menores que cumplen 15" ("Necesitan su propia cuenta para seguir en el grupo: avísale al titular."): "Lucía Menor", "Cumple 15 el 25/11/2026", "Titular: Teresa Titular (qa-titular@parquesur.test)". | OK |
| PAN-AVI-03 | P2 | Fuera del rango de 90 días | Mateo (13 años) no aparece. | Solo los que cumplen 15 dentro de 90 días. | Mateo (13) no aparece. | OK |
| PAN-AVI-04 | P2 | Ya cumplió 15 | Sumar como Admin (ADM-MIE-04) un menor que cumple 15 mañana y verlo al día siguiente (o, si se ejecuta en varios días, observar a Lucía después de su cumpleaños). | "Cumplió 15 el {fecha}", resaltado como vencido, primero en la lista. | El 12/10 a las 00:05: "Quince Mañana" con "Cumplió 15 el 12/10/2026" (clase overdue), primera en la lista. | OK |
| PAN-AVI-05 | P1 | Categorías para el año que viene | Punto A. | Panel "Categorías para {Y+1}" ("Con la edad deportiva de {Y+1} ya no entran en su categoría actual."). "Sofía Menor" con "QA Hockey · QA Mini (Hasta 10 años)" y "Edad deportiva en {Y+1}: 11 años". Enlaza a su afiliación. | "Categorías para 2027" ("Con la edad deportiva de 2027 ya no entran en su categoría actual."): "Sofía Menor", "QA Hockey · QA Mini (Hasta 10 años)", "Edad deportiva en 2027: 11 años". | OK |
| PAN-AVI-06 | P2 | Los que siguen entrando no aparecen | Mateo (QA Sub 14 M, 14 el año que viene) y Mía (13). | No aparecen. | Mateo (QA Sub 14 M B) y Mía (QA Sub 14 F) no aparecen. | OK |
| PAN-AVI-07 | P2 | Resolver un aviso | Cambiar la categoría de Sofía a una que admita 11 años (crear "QA Sub 12 F", Femenina 11–12, si hace falta) con ADM-INS-07. | Sofía desaparece de "Categorías para {Y+1}". | Hacía falta una categoría que admita a Sofía hoy (10) y el año que viene (11): se creó "QA Sub 12 F" (Femenina 10–12) y se la cambió. Desaparece la lista "Categorías para 2027". Observación: con una categoría 11–12 (como decía el caso) no se puede cambiar hasta enero, porque hoy no admite a Sofía. | OK |
| PAN-AVI-08 | P3 | Más de 20 avisos | Solo si hay más de 20 casos. | "y N más" al pie de la lista. Difícil de armar a mano: opcional. | No hay más de 20 casos. | Bloqueado |
| PAN-AVI-09 | P2 | Error del bloque | Offline al cargar el Panel. | La sección aparece con el mensaje de error (falló), sin afectar al resto. | Haciendo fallar /stats/alerts aparece la sección "Avisos" con el error "No se puede conectar con el servidor. Revisa tu conexión.". | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
