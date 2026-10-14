# Editar y suspender un partido

**Objetivo:** demostrar que el gestor (quien entrena la categoría o un Admin) puede editar o suspender un partido
mientras esté abierto (programado y sin empezar):
- Los cambios que importan avisan a los citados: fecha, hora, presentación, lugar, rival o localía. Corregir solo las
  indicaciones no avisa.
- Suspender avisa a todos los citados y deja el partido en el historial como "Suspendido".

**Alcance:** "Editar" y "Suspender" del detalle `/matches/:id`.
**Precondiciones:** el partido de PAR-CRE-02 con citados.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11-12/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAR-EDI-01 | P1 | Acciones del gestor | Elena → detalle. | Botones "Editar", "Citación" y "Suspender". Un citado (Tamara) no los ve. | Elena ve "Editar", "Citación" y "Suspender"; Tamara no ve ninguno. | OK |
| PAR-EDI-02 | P1 | Cambiar la hora | "Editar" → hora 16:00 → "Guardar". | El diálogo "Editar partido" precarga los datos (sin la lista de citados). Aviso "Partido actualizado"; el detalle muestra 16:00. Tamara y Teresa reciben "Cambió el partido: QA Primera F vs Club Atlético QA" (Teresa también por Lucía, según la regla de un aviso por destinatario; anotar cuántos recibe). | "Editar partido" precargado y sin la lista de citados. Hora 16:00 → "Partido actualizado". Tamara y Teresa reciben "Cambió el partido: …" ("…ahora es el miércoles 14/10 a las 16:00…"); Teresa recibe uno solo. | OK |
| PAR-EDI-03 | P1 | Corregir solo las indicaciones no avisa | "Editar" → cambiar solo las indicaciones. | Se guarda; **ningún** citado recibe un aviso. | Cambiar solo las indicaciones guarda sin generar ninguna notificación. | OK |
| PAR-EDI-04 | P2 | Cambiar la localía o el lugar | Pasar a Visitante y cambiar el lugar. | Avisa "Cambió el partido…"; el detalle muestra "De visitante" y el lugar nuevo. | Visitante y lugar "Club Atlético, cancha 3": "Cambió el partido…" con "de visitante" y el lugar nuevo. | OK |
| PAR-EDI-05 | P1 | Suspender | "Suspender". | Confirmación "Suspender el partido": "Se avisará a los 3 citados. El partido queda en el historial como suspendido." Al confirmar: aviso "Partido suspendido"; badge "Suspendido" y título tachado; sin los botones "Editar", "Citación" ni "Suspender". Los citados reciben "Se suspendió el partido: …" con el icono en tono negativo. | Partido "En Vivo QA": "Suspender el partido" ("Se avisará a los 3 citados. El partido queda en el historial como suspendido."), foco en Cancelar. "Partido suspendido": badge "Suspendido", título tachado (clase cancelled), sin botones. Tamara recibe "Se suspendió el partido: …" en vivo. | OK |
| PAR-EDI-06 | P1 | El suspendido sigue en la agenda | Inicio de Tamara y plantel de Elena. | El partido aparece con el badge "Suspendido" (no desaparece). | En el Inicio de Tamara y en el de Elena los partidos suspendidos siguen con el badge "Suspendido". | OK |
| PAR-EDI-07 | P1 | No se edita un partido empezado | Con el partido de PAR-CIT-12 ya empezado, Elena abre el detalle. | No hay botones de gestión. Si la página estaba abierta y se toca "Editar" → guardar: "El partido ya empezó: no se puede cambiar." | Con el partido empezado, Elena abre el detalle y no hay Editar / Citación / Suspender. | OK |
| PAR-EDI-08 | P2 | Mover a una fecha pasada | "Editar" → día de ayer (escrito a mano). | "El partido no puede ser en el pasado" o "El partido tiene que ser en el futuro." | Mover al 10/10: "El partido no puede ser en el pasado". | OK |
| PAR-EDI-09 | P2 | Gestión del Admin | `qa-admin` abre la URL del partido. | El Admin ve el partido y puede editarlo y suspenderlo. **Limitación conocida**: el Admin que no entrena la categoría no puede cambiar la citación desde la app (el diálogo usa el plantel del entrenador); anotar qué pasa al tocar "Citación". | El Admin ve Editar / Citación / Suspender y puede editar ("Partido actualizado") y suspender. Al tocar "Citación" aparece "Solo quien entrena esta categoría puede ver su plantel." (la limitación conocida, con un mensaje que no explica qué pasa). | Falla |
| PAR-EDI-10 | P3 | Suspender sin citados | Suspender el partido de PAR-CRE-08. | La confirmación dice "Se avisará a los 0 citados…" (anotar el texto). Nadie recibe avisos. | "Sin Citados QA" suspendido por el Admin: "Se avisará a los 0 citados. …" (texto poco natural); nadie recibe avisos. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| PAR-EDI-09 | Media | Un Admin que no entrena la categoría puede editar y suspender un partido, pero "Citación" falla con "Solo quien entrena esta categoría puede ver su plantel." (el diálogo usa el plantel del entrenador). Limitación conocida, con un mensaje que no explica qué pasa. | Como Admin, abrir un partido de una categoría que no entrena y tocar "Citación". |
| PAR-EDI-10 | Baja | La confirmación dice "Se avisará a los 0 citados." cuando no hay nadie citado. | Suspender un partido sin citados. |
