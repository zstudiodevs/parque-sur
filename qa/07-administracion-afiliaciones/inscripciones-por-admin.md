# Inscripciones gestionadas por el Admin

**Objetivo:** demostrar que el Admin:
- revisa las inscripciones pendientes desde el listado o desde el detalle de la afiliación (aprobar, o rechazar con
  motivo);
- inscribe a un socio, y esa inscripción nace activa;
- le cambia la categoría a una inscripción, conservándola, con las mismas reglas de género y edad;
- la da de baja.

Cada acción avisa al socio, o al titular si es un menor sin cuenta.

**Alcance:** `/admin/enrollments` y el menú de inscripciones en `/admin/memberships/:id`.
**Precondiciones:** las inscripciones pendientes del elenco (AFI-INS-01…07).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ADM-INS-01 | P1 | Aprobar desde el listado | Inscripciones → Pendientes. Aprobar con ✓ las de Sofía, Mateo, Mía, Lucía, Tamara, Teresa (QA Hockey) e Iván (QA Hockey y QA Básquet). | Cada fila: socio (enlace a su afiliación), "Sin cuenta · N.º" para los menores, "QA Hockey · categoría", "Solicitada el …", el badge "Pendiente" y los botones "Rechazar a …" / "Aprobar a …". Al aprobar, desaparece de Pendientes y baja el contador. | Pendientes (9): cada fila con el socio, "Sin cuenta · N.º" en los menores, "QA Hockey · categoría", "Solicitada el 11/10/2026", badge Pendiente y los botones "Rechazar a …" / "Aprobar a …". Al aprobar desaparecen y baja el contador. Aviso: "Teresa Titular inscripto en QA Hockey" (el texto no concuerda en género). | OK |
| ADM-INS-02 | P1 | Aviso de la aprobación | Entrar como Iván y como Teresa. | Iván: "Inscripción a QA Hockey aprobada" ("Tu inscripción en QA Hockey, categoría QA Primera M, fue aprobada."). Teresa recibe la de cada menor ("La inscripción de Sofía Menor en QA Hockey…") y la suya. Tamara (con cuenta) recibe la suya, no Teresa. | Iván: "Inscripción a QA Hockey aprobada" ("Tu inscripción en QA Hockey, categoría QA Primera M, fue aprobada.") y la de QA Básquet. Teresa recibe las de Sofía, Mateo, Mía y Lucía ("La inscripción de Sofía Menor en QA Hockey…") y la suya. Tamara recibe la suya; Teresa no recibe la de Tamara. | OK |
| ADM-INS-03 | P1 | Rechazar con motivo | `qa-adulto2` pide QA Básquet → QA Libre M. Admin → "Rechazar" con "Cupo completo". | Diálogo "Rechazar QA Básquet de Adrián Adulto"; el motivo es obligatorio ("Indica el motivo") y de hasta 500 caracteres. Al confirmar: Adrián recibe "Inscripción a QA Básquet rechazada" con "Motivo: Cupo completo". | "Rechazar QA Básquet de Adrián Adulto" ("El socio verá el motivo junto a la inscripción."); vacío → "Indica el motivo". Con "Cupo completo": "Inscripción rechazada". Adrián recibe "Inscripción a QA Básquet rechazada" ("Tu inscripción en QA Básquet fue rechazada. Motivo: Cupo completo"). | OK |
| ADM-INS-04 | P1 | Filtros del listado | "Todas" → Deporte QA Básquet; Estado Rechazada / Inscripto / Baja. | Solo las que coinciden. Sin resultados: "No hay inscripciones con esos filtros." | Todas + QA Básquet: 6 filas (Inscripto, Baja, Rechazada); + Rechazada: 1; + Baja: 3 (las solicitudes retiradas figuran como Baja). QA Tenis: "No hay inscripciones con esos filtros.". | OK |
| ADM-INS-05 | P1 | Filtros desde la URL | Abrir `/admin/enrollments?view=all&status=Active&sportId={id de QA Hockey}`. | Abre con los tres filtros aplicados. Valores inválidos se ignoran. | ?view=all&status=Active&sportId={QA Hockey} abre con los tres filtros y 8 inscriptos. **Con ?sportId=abc la pantalla muestra "Revisa los datos: alguno no es válido."** (view y status inválidos sí se ignoran). | Falla |
| ADM-INS-06 | P1 | El Admin inscribe a un socio | Detalle de Teresa → ⋮ de Adrián → "Inscribir a un deporte" → QA Hockey → QA Primera M. | El diálogo no dice "El club revisará…". La inscripción nace "Inscripto". Adrián recibe "Nueva inscripción a QA Hockey" ("…ya está activa."). La cuota de Teresa sube $ 15.000. | Diálogo con la nota "El club revisará la inscripción antes de confirmarla." (no corresponde para el Admin). Adrián → QA Primera M nace "Inscripto"; aviso "Adrián inscripto"; Adrián recibe "Nueva inscripción a QA Hockey" ("…ya está activa."). La cuota de Teresa sube de $ 125.000 a $ 140.000. | OK |
| ADM-INS-07 | P1 | Cambiar la categoría | ⋮ de la inscripción de Mateo (QA Sub 14 M) → "Cambiar categoría". | Diálogo "Cambiar categoría" con el deporte fijo; categorías filtradas por género y edad (QA Primera M deshabilitada para 13 años). Elegir otra válida (crear antes una categoría masculina 12–14, "QA Sub 14 M B", si hace falta) → "Guardar". La inscripción conserva su estado y fecha; cambia la categoría. Teresa recibe "Cambio de categoría en QA Hockey". | "Cambiar categoría": deporte QA Hockey fijo (deshabilitado); QA Primera M deshabilitada por edad (13). Se creó "QA Sub 14 M B" (12–14) y Mateo pasó a ella: "Categoría cambiada", sigue "Inscripto". Teresa recibe "Cambio de categoría en QA Hockey" ("La inscripción de Mateo Menor en QA Hockey pasó a la categoría QA Sub 14 M B."). | OK |
| ADM-INS-08 | P2 | Cambiar a una categoría que no corresponde | Intentar cambiar a Sofía a QA Sub 14 F. | Opción deshabilitada con el motivo de edad (o "La categoría no corresponde a la edad del socio (edad al 31/12)."). | Para Sofía, QA Sub 14 F aparece deshabilitada con "No corresponde a su edad (10)"; solo QA Mini habilitada. | OK |
| ADM-INS-09 | P1 | Dar de baja | ⋮ de la inscripción de Adrián en QA Hockey → "Dar de baja". | Confirmación "¿Dar de baja a Adrián de QA Hockey?" ("Deja de sumarse a la cuota desde ahora."). Queda "Baja"; la cuota baja; Adrián recibe "Baja de QA Hockey". | "¿Dar de baja a Adrián de QA Hockey?" ("Deja de sumarse a la cuota desde ahora."); "Baja registrada"; la cuota vuelve a $ 125.000; Adrián recibe "Baja de QA Hockey". | OK |
| ADM-INS-10 | P2 | Aprobar o rechazar desde el detalle | Con una inscripción pendiente, ⋮ → "Aprobar inscripción" / "Rechazar inscripción". | Mismo resultado que desde el listado. | Con QA Básquet pendiente de Adrián, el menú del detalle ofrece Aprobar inscripción / Rechazar inscripción / Cambiar categoría / Retirar solicitud. "Aprobar inscripción" → "Adrián inscripto en QA Básquet". | OK |
| ADM-INS-11 | P2 | Inscripciones de afiliaciones no activas | Revisar si en Pendientes aparecen inscripciones de una afiliación suspendida. | No aparecen como revisables (las suspendidas no se aprueban). | Con Iván suspendido, su inscripción de QA Pádel (suspendida) no aparece en Pendientes ("No hay inscripciones pendientes."). | OK |
| ADM-INS-12 | P2 | Categoría inactiva | Desactivar QA Sub 14 F e intentar inscribir a alguien en ella desde el Admin. Reactivarla al terminar. | No se ofrece, o "Esa categoría o su deporte no están disponibles." | Con QA Mini desactivada, al inscribir a Toto (7) no se ofrece QA Mini (las demás, deshabilitadas por edad o género). Se reactivó. | OK |
| ADM-INS-13 | P3 | Paginado | Con más inscripciones que una página. | El paginador en español; el orden de la más reciente a la más antigua. | 15 inscripciones en total: no alcanza para el paginador. | Bloqueado |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| ADM-INS-05 | Baja | Un `sportId` inválido en la URL de Inscripciones no se ignora: la pantalla muestra "Revisa los datos: alguno no es válido.". | Abrir `/admin/enrollments?sportId=abc`. |
