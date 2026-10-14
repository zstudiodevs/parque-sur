# Inscripciones a deportes (autogestión)

**Objetivo:** demostrar que, con la afiliación y el miembro activos:
- el titular inscribe a cualquiera del grupo y cada socio con cuenta se inscribe a sí mismo;
- la inscripción queda pendiente hasta que el club la apruebe;
- solo se ofrecen las categorías que aceptan el género y la edad deportiva (edad al 31/12);
- hay una sola inscripción viva por socio y deporte;
- se puede retirar una solicitud o darse de baja.

**Alcance:** "Inscribir a un deporte" en `/membership` y `EnrollDialog`.
**Precondiciones:** afiliaciones de Teresa e Iván **activas** (ADM-APR-01), deportes, categorías y aranceles cargados.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| AFI-INS-01 | P1 | Autoinscripción de un socio individual | `qa-individual` → "Inscribir a un deporte" → QA Hockey → QA Primera M → "Inscribir". | El diálogo "Inscribir a Iván" muestra "Iván Individual · Masculino · 30 años al 31/12", el hint "Suma $ 15.000 al mes a la cuota" y "El club revisará la inscripción antes de confirmarla." Aviso "Inscripción enviada: el club la revisará." La inscripción aparece "QA Hockey · QA Primera M" con el badge "Pendiente". La cuota **no** cambia todavía. | Diálogo "Inscribir a Iván": "Iván Individual · Masculino · 30 años al 31/12", hint "Suma $ 15.000 al mes a la cuota", nota "El club revisará la inscripción antes de confirmarla.". Aviso "Inscripción enviada: el club la revisará."; "QA Hockey · QA Primera M" Pendiente; la cuota sigue en $ 20.000. | OK |
| AFI-INS-02 | P1 | Segunda inscripción en otro deporte | Iván → QA Básquet → QA Libre M. | Pendiente. Las dos inscripciones listadas. | QA Básquet → QA Libre M: Pendiente; las dos inscripciones listadas. | OK |
| AFI-INS-03 | P1 | Categorías filtradas por género y edad | Iván abre el diálogo y elige QA Hockey. | QA Primera M habilitada. QA Sub 14 F, QA Sub 14 M, QA Primera F y QA Mini **deshabilitadas** con el motivo (por ejemplo "Solo femenina" o "No corresponde a su edad (30)"). | QA Primera M habilitada; QA Sub 14 M y QA Mini "No corresponde a su edad (30)"; QA Sub 14 F y QA Primera F "Solo femenina" (deshabilitadas). La categoría inactiva no aparece. | OK |
| AFI-INS-04 | P1 | Una inscripción viva por deporte | Iván intenta inscribirse de nuevo a QA Hockey. | QA Hockey no se ofrece, o se rechaza con "Ya está inscripto (o tiene una solicitud) en ese deporte." | Con QA Hockey ya pedido, el selector de deportes ya no lo ofrece. | OK |
| AFI-INS-05 | P1 | El titular inscribe a un menor | Teresa → "Inscribir a un deporte" → menú con todo el grupo → Sofía → QA Hockey. | "Sofía Menor · Femenino · 10 años al 31/12". Habilitadas: QA Mini (mixta, hasta 10). Deshabilitadas: Sub 14 F ("No corresponde a su edad (10)"), las masculinas y las de 15+. Inscribir en QA Mini → Pendiente. | Menú con todo el grupo (sin Benja, pendiente). Sofía: "10 años al 31/12"; QA Mini habilitada; las demás deshabilitadas ("No corresponde a su edad (10)" / "Solo masculina"). Pendiente. | OK |
| AFI-INS-06 | P1 | Inscribir al resto del grupo | Teresa inscribe a Mateo → QA Sub 14 M, a Mía → QA Sub 14 F, a Lucía → QA Primera F (edad deportiva 15 con 14 años reales: debe permitirse), a Tamara → QA Primera F y a sí misma → QA Primera F. | Todas quedan Pendiente. Tamara (16 años) solo tiene habilitada QA Primera F en QA Hockey. | Mateo → QA Sub 14 M, Mía → QA Sub 14 F, Lucía → QA Primera F ("15 años al 31/12" con 14 reales: permitido), Tamara → QA Primera F (solo esa habilitada), Teresa → QA Primera F. Todas Pendiente. | OK |
| AFI-INS-07 | P1 | Un socio con cuenta se inscribe a sí mismo | `qa-adulto2` → Mi afiliación. | El botón "Inscribir a un deporte" solo le permite inscribirse a **sí mismo** (no ofrece a Sofía ni a otros). QA Básquet → QA Libre M → Pendiente. | Adrián: el botón abre directamente "Inscribir a Adrián" (sin menú de miembros). QA Básquet → QA Libre M: Pendiente. | OK |
| AFI-INS-08 | P1 | Retirar una solicitud | Adrián → menú (⋯) de su inscripción pendiente → "Retirar solicitud". | Confirmación con el botón "Retirar". La inscripción desaparece o queda "Baja". | Menú de la inscripción → "Retirar solicitud"; confirmación "¿Retirar la solicitud?" ("Se retirará la inscripción de Adrián a QA Básquet."); "Solicitud retirada" y desaparece. | OK |
| AFI-INS-09 | P1 | Darse de baja de una inscripción activa | Después de ADM-INS-01 (aprobadas), Iván → ⋯ de QA Básquet → "Dar de baja". | Confirmación: "Dejará de sumarse a la cuota desde ahora…" con "Dar de baja". La inscripción queda "Baja" y la cuota baja $ 10.000. Volver a inscribirlo y aprobar para mantener los datos del elenco. | "Dar de baja" → "¿Dar de baja a Iván de QA Básquet?" ("Dejará de sumarse a la cuota desde ahora. Para volver tendrá que inscribirse de nuevo."); "Baja registrada". La cuota baja de $ 45.000 a $ 35.000. Se volvió a inscribir y el Admin lo aprobó (vuelve a $ 45.000). | OK |
| AFI-INS-10 | P1 | No se inscribe sin afiliación activa | `qa-rechazado` con la afiliación pendiente. | No aparece "Inscribir a un deporte". | Rodrigo (pendiente) solo tiene "Retirar solicitud". | OK |
| AFI-INS-11 | P2 | Un miembro pendiente no se inscribe | Benja Pendiente (AFI-GRU-14, pendiente). | No aparece en el menú de "Inscribir a un deporte" ni tiene esa acción. | Benja (pendiente) no aparece en el menú de "Inscribir a un deporte". | OK |
| AFI-INS-12 | P2 | Ver el motivo del rechazo | Después de ADM-INS (rechazo con el motivo "Cupo completo"), ver la inscripción. | Badge "Rechazada" y debajo «Cupo completo». | "QA Básquet · QA Libre M" con «Cupo completo» y el badge "Rechazada". | OK |
| AFI-INS-13 | P2 | Volver a pedir tras el rechazo | Inscribirse de nuevo al deporte rechazado. | Se permite (una rechazada no es viva). | Adrián vuelve a pedir QA Básquet: "Inscripción enviada". (Después la retiró.) | OK |
| AFI-INS-14 | P2 | Deporte sin categorías disponibles | Desactivar todas las categorías de QA Básquet y abrir el diálogo. Reactivarlas al terminar. | QA Básquet no se ofrece o la lista de categorías dice "Elige primero un deporte" o "No hay deportes disponibles para inscribirse." Anotar. | QA Tenis no tiene categorías y **se ofrece igual**: al elegirlo, el selector de categoría dice "Elige primero un deporte" (con el deporte ya elegido) y al enviar "Elige una categoría". | Falla |
| AFI-INS-15 | P2 | Validaciones del diálogo | "Inscribir" sin elegir nada. | "Elige un deporte" / "Elige una categoría". | "Elige un deporte" / "Elige una categoría". | OK |
| AFI-INS-16 | P2 | Con la afiliación suspendida | Durante ADM-CIC-02 (afiliación de Iván suspendida), abrir Mi afiliación. | El aviso "Tu afiliación está suspendida. Acércate a la secretaría del club para regularizarla." No se puede inscribir. Las inscripciones aparecen "Suspendida". | Ejecutado en la fase 07: con Iván suspendido, aviso "Tu afiliación está suspendida…", sin "Inscribir a un deporte" y las inscripciones "Suspendida". | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| AFI-INS-14 | Baja | Un deporte activo sin categorías (QA Tenis) se ofrece en "Inscribir a un deporte"; al elegirlo, el selector de categoría muestra "Elige primero un deporte" aunque ya se eligió. | Socio activo → Inscribir a un deporte → QA Tenis. Esperado: no ofrecerlo, o decir "Este deporte no tiene categorías disponibles". |
| ADM-INS-01 | Baja | El aviso al aprobar una inscripción no concuerda en género: "Teresa Titular inscripto en QA Hockey". | Inscripciones → Aprobar la de una socia. |
