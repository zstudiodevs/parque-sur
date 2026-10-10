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
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAR-CIT-01 | P1 | El jugador confirma | Tamara → Inicio → tarjeta del partido → "Va". | Aviso "Asistencia confirmada"; su badge cambia a "Va" y el botón "Va" queda deshabilitado (elegido). | | |
| PAR-CIT-02 | P1 | El titular contesta por su grupo | Teresa → Inicio. | En la tarjeta aparecen las filas de Teresa, Tamara y Lucía (las tres de su grupo), cada una con "Va" / "No va". Teresa marca "No va" para Lucía: aviso "Avisaste que no va". | | |
| PAR-CIT-03 | P1 | El entrenador ve el resumen | Elena → detalle del partido. | "1 va · 1 no · 1 sin responder". Cada citado con su badge (Va / No va / Sin responder) y "hace X" desde la respuesta. | | |
| PAR-CIT-04 | P1 | Cambiar de opinión | Tamara pasa a "No va" y luego otra vez a "Va". | Se acepta cada cambio; el resumen del entrenador se actualiza. | | |
| PAR-CIT-05 | P1 | Contestar desde el detalle | Teresa abre el detalle y contesta por ella misma con "Va". | Los botones "Va" / "No va" aparecen solo en las filas que le tocan (marcadas como propias); en las demás no hay botones. | | |
| PAR-CIT-06 | P1 | Un tercero no contesta | Adrián (del mismo grupo, sin ser titular y sin estar citado) abre la URL del detalle. | Adrián no responde por nadie del grupo (solo el titular lo hace), así que no tiene acceso: "Este partido no es de una categoría tuya ni tiene citado a nadie de tu grupo." En ningún caso aparecen botones para contestar por Lucía o Tamara. | | |
| PAR-CIT-07 | P1 | Cambiar la citación | Elena → "Citación" → sacar a Lucía → "Guardar citación". | El diálogo "Citación": "N de M citados. Los nuevos reciben un aviso, y también los que dejan de estar citados." Aviso "Citación actualizada". Lucía desaparece de los citados; Teresa y Tamara **conservan** sus respuestas. Teresa recibe "Lucía Menor ya no está citado: …". | | |
| PAR-CIT-08 | P1 | Volver a citar | "Citación" → volver a marcar a Lucía. | Lucía vuelve como "Sin responder" (su respuesta anterior no se conserva). Teresa recibe "Citaron a Lucía Menor: …". | | |
| PAR-CIT-09 | P2 | Citado que ya no juega | Dar de baja a Tamara de QA Hockey (Admin) y abrir "Citación". Volver a inscribirla y aprobar al terminar. | Tamara sigue en la lista del diálogo (estaba citada) y se puede mantener o sacar. Una vez sacada, no se la puede volver a citar mientras no tenga una inscripción activa. | | |
| PAR-CIT-10 | P2 | Sin aclaración desde la app | Buscar dónde dejar una aclaración al contestar (por ejemplo, "llego tarde"). | La especificación prevé una aclaración (`note`, hasta 200 caracteres) que el entrenador ve bajo el citado. **Anotar si la UI permite escribirla**: si no, es un hallazgo (falta en el frontend). | | |
| PAR-CIT-11 | P1 | No se contesta un partido suspendido | Suspender el partido (PAR-EDI-05) y entrar como Tamara. | La tarjeta muestra "Suspendido" sin los botones "Va" / "No va". | | |
| PAR-CIT-12 | P1 | No se contesta un partido empezado | Crear un partido para dentro de 10 minutos con Tamara citada. Esperar a que empiece. Recargar como Tamara. | Ya no aparecen los botones. Si la página estaba abierta desde antes y se toca "Va": "El partido ya empezó: no se puede cambiar." | | |
| PAR-CIT-13 | P2 | Doble clic en "Va" | Doble clic rápido. | Un solo cambio; los botones se deshabilitan mientras guarda. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
