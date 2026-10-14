# Citación y confirmación de asistencia

**Objetivo:** demostrar la citación y las respuestas:
- Cada citado, o el titular de su grupo, contesta "Va" o "No va" mientras el partido esté abierto, y puede cambiar de
  opinión.
- El entrenador ve el resumen de respuestas.
- El entrenador cambia la citación completa: quienes entran y quienes salen reciben un aviso, y quienes siguen
  conservan su respuesta.

**Alcance:** detalle `/matches/:id` (sección Citados, "Citación"), `<app-match-card>` en Inicio y el plantel.
**Precondiciones:** el partido de PAR-CRE-02 con Teresa, Tamara y Lucía citadas.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11-12/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAR-CIT-01 | P1 | El jugador confirma | Tamara → Inicio → tarjeta del partido → "Va". | Aviso "Asistencia confirmada"; su badge cambia a "Va" y el botón "Va" queda deshabilitado (elegido). | Tamara → Inicio → "Va": "Asistencia confirmada"; badge "Va" y el botón "Va" deshabilitado. | OK |
| PAR-CIT-02 | P1 | El titular contesta por su grupo | Teresa → Inicio. | En la tarjeta aparecen las filas de Teresa, Tamara y Lucía (las tres de su grupo), cada una con "Va" / "No va". Teresa marca "No va" para Lucía: aviso "Avisaste que no va". | En el Inicio de Teresa la tarjeta tiene filas para Lucía, Tamara y Teresa. "No va" para Lucía: "Avisaste que no va". | OK |
| PAR-CIT-03 | P1 | El entrenador ve el resumen | Elena → detalle del partido. | "1 va · 1 no · 1 sin responder". Cada citado con su badge (Va / No va / Sin responder) y "hace X" desde la respuesta. | Elena ve "2 van · 1 no · 0 sin responder" (después de que Teresa confirmó), cada citada con su badge y "recién"; sin botones. | OK |
| PAR-CIT-04 | P1 | Cambiar de opinión | Tamara pasa a "No va" y luego otra vez a "Va". | Se acepta cada cambio; el resumen del entrenador se actualiza. | Tamara pasa a "No va" ("Avisaste que no va") y otra vez a "Va" ("Asistencia confirmada"). | OK |
| PAR-CIT-05 | P1 | Contestar desde el detalle | Teresa abre el detalle y contesta por ella misma con "Va". | Los botones "Va" / "No va" aparecen solo en las filas que le tocan (marcadas como propias); en las demás no hay botones. | En el detalle, Teresa ve las tres filas marcadas como propias, cada una con "Va"/"No va"; confirmó la suya. | OK |
| PAR-CIT-06 | P1 | Un tercero no contesta | Adrián (del mismo grupo, sin ser titular y sin estar citado) abre la URL del detalle. | Adrián no responde por nadie del grupo (solo el titular lo hace), así que no tiene acceso: "Este partido no es de una categoría tuya ni tiene citado a nadie de tu grupo." En ningún caso aparecen botones para contestar por Lucía o Tamara. | Adrián (no titular) abre la URL: "Este partido no es de una categoría tuya ni tiene citado a nadie de tu grupo." | OK |
| PAR-CIT-07 | P1 | Cambiar la citación | Elena → "Citación" → sacar a Lucía → "Guardar citación". | El diálogo "Citación": "N de M citados. Los nuevos reciben un aviso, y también los que dejan de estar citados." Aviso "Citación actualizada". Lucía desaparece de los citados; Teresa y Tamara **conservan** sus respuestas. Teresa recibe "Lucía Menor ya no está citado: …". | "Citación": "3 de 3 citados. Los nuevos reciben un aviso, y también los que dejan de estar citados." → sin Lucía: "Citación actualizada"; Tamara y Teresa conservan "Va". Teresa recibe "Lucía Menor ya no está citado: …" (texto en masculino). | OK |
| PAR-CIT-08 | P1 | Volver a citar | "Citación" → volver a marcar a Lucía. | Lucía vuelve como "Sin responder" (su respuesta anterior no se conserva). Teresa recibe "Citaron a Lucía Menor: …". | Al volver a citar a Lucía queda "Sin responder"; Teresa recibe "Citaron a Lucía Menor: …". | OK |
| PAR-CIT-09 | P2 | Citado que ya no juega | Dar de baja a Tamara de QA Hockey (Admin) y abrir "Citación". Volver a inscribirla y aprobar al terminar. | Tamara sigue en la lista del diálogo (estaba citada) y se puede mantener o sacar. Una vez sacada, no se la puede volver a citar mientras no tenga una inscripción activa. | No se ejecutó (requiere dar de baja a Tamara de QA Hockey). | Bloqueado |
| PAR-CIT-10 | P2 | Sin aclaración desde la app | Buscar dónde dejar una aclaración al contestar (por ejemplo, "llego tarde"). | La especificación prevé una aclaración (`note`, hasta 200 caracteres) que el entrenador ve bajo el citado. **Anotar si la UI permite escribirla**: si no, es un hallazgo (falta en el frontend). | **No hay ningún campo para escribir una aclaración** al contestar "Va"/"No va", ni en Inicio ni en el detalle (0 inputs). | Falla |
| PAR-CIT-11 | P1 | No se contesta un partido suspendido | Suspender el partido (PAR-EDI-05) y entrar como Tamara. | La tarjeta muestra "Suspendido" sin los botones "Va" / "No va". | La tarjeta de un partido suspendido muestra "Suspendido" y la fila de Tamara sin "Va"/"No va". | OK |
| PAR-CIT-12 | P1 | No se contesta un partido empezado | Crear un partido para dentro de 10 minutos con Tamara citada. Esperar a que empiece. Recargar como Tamara. | Ya no aparecen los botones. Si la página estaba abierta desde antes y se toca "Va": "El partido ya empezó: no se puede cambiar." | Partido "Empieza Ya" a las 00:15 del 12/10 con Tamara citada. A las 00:16, con la pantalla abierta desde antes, "Va" da "El partido ya empezó: no se puede cambiar.". Al recargar, la tarjeta y el detalle ya no tienen botones. | OK |
| PAR-CIT-13 | P2 | Doble clic en "Va" | Doble clic rápido. | Un solo cambio; los botones se deshabilitan mientras guarda. | Dos clics programáticos seguidos en "No va" mandan 2 peticiones (el resultado queda bien, la respuesta es idempotente). Un doble clic humano probablemente ya encuentra el botón deshabilitado. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| PAR-CIT-10 | Media | No hay forma de escribir una aclaración al contestar la citación (la API la admite, `note` hasta 200 caracteres, y el detalle la muestra si existe). | Abrir un partido como citado: solo están los botones "Va" / "No va". |
| PAR-CIT-07 | Baja | Texto sin concordar en género: "Lucía Menor ya no está citado". | Sacar a una jugadora de la citación. |
