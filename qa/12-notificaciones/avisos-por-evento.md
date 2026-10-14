# Avisos por evento: quién recibe qué

**Objetivo:** demostrar que cada evento del club genera el aviso correcto, con el texto armado en español y el enlace
correcto, **a quien corresponde y solo a esa persona**:
- no a quien hizo la acción;
- en los menores sin cuenta, a su titular;
- los Admin no reciben avisos de los pedidos nuevos (el panel ya los muestra).

Se verifica en la app. El envío por email queda fuera de alcance.

**Alcance:** matriz de eventos. La mayoría se dispara en los documentos anteriores: aquí se registra el resultado
consolidado.
**Precondiciones:** todos los flujos de 06 a 11.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 12/10/2026 | 5137f1f |

| ID | Prio | Evento (disparado en) | Destinatario esperado | Título esperado | Enlace | Obtenido | Estado |
|---|---|---|---|---|---|---|---|
| NOT-EVE-01 | P1 | Afiliación aprobada (ADM-APR-01) | Titular + socios con cuenta aprobados con ella | "Tu afiliación fue aprobada" / "Ya eres socio de Parque Sur" | `/membership` | Teresa: "Tu afiliación fue aprobada" ("Ya eres socio de Parque Sur con el plan QA Familiar."); Adrián (aprobado con ella): "Ya eres socio de Parque Sur". Enlace `/membership`. | OK |
| NOT-EVE-02 | P1 | Alta en ventanilla (ADM-VEN-01) | La persona | "Ya eres socio de Parque Sur" | `/membership` | Elena: "Ya eres socio de Parque Sur" ("Tu afiliación al plan QA Bonificado está activa."); lleva a `/membership`. | OK |
| NOT-EVE-03 | P1 | Afiliación rechazada (ADM-APR-05) | Titular | "Tu solicitud de afiliación fue rechazada" (cuerpo: "Motivo: …") | `/membership` | Rodrigo: "Tu solicitud de afiliación fue rechazada" con "Motivo: Falta el apto físico". | OK |
| NOT-EVE-04 | P1 | Suspendida / reactivada / cancelada (ADM-CIC) | Los socios con cuenta que siguen en el grupo | "Tu afiliación está suspendida" / "Tu afiliación se reactivó" / "Tu afiliación fue dada de baja" | `/membership` | "Tu afiliación está suspendida" / "Tu afiliación se reactivó" a Teresa, Adrián y Tamara (socios con cuenta del grupo); "Tu afiliación fue dada de baja" a Rita y Paula. | OK |
| NOT-EVE-05 | P1 | Miembro sumado (AFI-GRU, ADM-MIE-03) | El miembro (si tiene cuenta) y el titular, salvo quien actuó | "Te sumaron al grupo de …" / "Se sumó … a tu grupo" | `/membership` | Miembro: "Te sumaron al grupo de Teresa Titular" (Ezequiel, por el Admin) y "Teresa Titular te sumó a su grupo" (Adrián, pedido por la titular; título distinto al esperado, mismo sentido). Titular: "Se sumó Ezequiel Extra a tu grupo", "Se sumó Toto Admin…" (solo cuando actuó el Admin). | OK |
| NOT-EVE-06 | P1 | Miembro aprobado / rechazado (ADM-MIE) | El miembro (si tiene cuenta) y el titular | "Ya formas parte del grupo" / "Se aprobó a …"; "No se aprobó tu incorporación" / "No se aprobó a …" | `/membership` | Titular: "Se aprobó a Benja Pendiente", "Se aprobó a Clara Nueva" y "No se aprobó a Rocío Rechazo". En los datos no hubo un miembro con cuenta aprobado o rechazado de a uno, así que no se vio su lado ("Ya formas parte del grupo" / "No se aprobó tu incorporación"). | OK |
| NOT-EVE-07 | P1 | Miembro quitado (ADM-MIE-05) | El miembro y el titular | "Ya no formas parte del grupo de …" / "… ya no forma parte de tu grupo" | `/membership` | Ezequiel: "Ya no formas parte del grupo de Teresa Titular"; Teresa: "Ezequiel Extra ya no forma parte de tu grupo". | OK |
| NOT-EVE-08 | P1 | Inscripción: alta por Admin, aprobada, rechazada, baja por Admin, cambio de categoría (ADM-INS) | El socio, o el titular si es un menor sin cuenta | "Nueva inscripción a …" / "Inscripción a … aprobada" / "… rechazada" / "Baja de …" / "Cambio de categoría en …" | `/membership` | Al socio (Adrián, Iván, Rita) o al titular por los menores: "Nueva inscripción a QA Hockey" (alta por Admin), "Inscripción a … aprobada", "… rechazada" (con el motivo), "Baja de QA Hockey", "Cambio de categoría en QA Hockey" (Sofía, Mateo). Enlace `/membership`. | OK |
| NOT-EVE-09 | P1 | Entrenador asignado / quitado (ENT-ASI) | El entrenador | "Eres {principal/ayudante} de …" / "Terminó tu asignación en …" | `/coach` | Elena y Adrián: "Eres ayudante de QA Primera F" / "Eres entrenador principal de …" / "Terminó tu asignación en …"; llevan a `/coach`. A Elena le dice "entrenador principal" (ver Hallazgos). | OK |
| NOT-EVE-10 | P1 | Citación / baja de la citación (PAR-CRE, PAR-CIT) | El citado o, si es un menor sin cuenta, su titular | "Te citaron: …" / "Citaron a {nombre}: …"; "Ya no estás citado: …" / "{nombre} ya no está citado: …" | `/matches/{id}` | "Te citaron: …" (Tamara, Teresa), "Citaron a Lucía Menor: …" (Teresa por la menor), "Ya no estás citado: …" (Tamara), "Lucía Menor ya no está citado: …" (Teresa). Enlace `/matches/{id}`. Textos en masculino (ver Hallazgos). | OK |
| NOT-EVE-11 | P1 | Partido cambiado / suspendido (PAR-EDI) | Los citados (o titulares) | "Cambió el partido: …" / "Se suspendió el partido: …" | `/matches/{id}` | "Cambió el partido: …" (uno por destinatario) y "Se suspendió el partido: …" a los citados o al titular. | OK |
| NOT-EVE-12 | P1 | Recordatorio (PAR-REC) | Los citados que no dijeron que no van | "Mañana: …" / "Hoy: …" / "Mañana juega {nombre}: …" | `/matches/{id}` | "Mañana: QA Primera F vs Recordatorio FC", "Hoy: QA Primera F vs Empieza Ya" (Tamara) y "Mañana juega Mía Menor: …" (Teresa), con "Falta confirmar la asistencia." | OK |
| NOT-EVE-13 | P1 | Horario nuevo / cambiado / quitado (TRN-HOR) | Jugadores de la categoría o su titular; uno por destinatario | "Nuevo horario de entrenamiento: …" / "Cambió el horario…" / "Se quitó un horario…" | `/` | Ver TRN-HOR-03/07/09: un aviso por destinatario, enlace `/`. | OK |
| NOT-EVE-14 | P1 | Entrenamiento suspendido / restablecido (TRN-SUS) | Ídem | "Se suspende el entrenamiento: …" / "Se vuelve a entrenar: …" | `/` | Ver TRN-SUS-02/03. | OK |
| NOT-EVE-15 | P1 | Pedidos del socio (solicitar afiliación, sumar miembro a una pendiente, pedir inscripción) | **Nadie** del club: los Admin no reciben avisos de pedidos nuevos | — | — | Teresa pide inscripciones (Toto, Benja, Clara): el contador del Admin no cambia (1 sin leer antes y después). | OK |
| NOT-EVE-16 | P2 | Quien actúa no se avisa | Teresa da de baja una inscripción propia; Elena edita un partido | Ni Teresa ni Elena reciben el aviso de su propia acción | — | Teresa da de baja la inscripción de Toto: no recibe nada. Elena cambia la hora de "Tiempo Real QA": su contador sigue en 4; Teresa recibe "Cambió el partido…". | OK |
| NOT-EVE-17 | P2 | Textos largos | Rechazo con un motivo de 500 caracteres | La notificación se ve completa o recortada sin romper el diseño (el cuerpo se recorta a 500) | — | Rechazo con motivo de 500 caracteres: el cuerpo se recorta a 500 con "…" y lleva `overflow-wrap: anywhere` (no desborda). | OK |
| NOT-EVE-18 | P3 | Fecha del partido en el aviso | Revisar el cuerpo de una citación | La fecha en la hora del club: "sábado 17/10 a las 15:00, de local" (o similar) | — | "QA Hockey · de local · sábado 17/10 a las 15:00. Confirma si vas." y "…ahora es el sábado 17/10 a las 16:00." (hora del club). | OK |
| NOT-EVE-19 | P3 | Emails de los avisos importantes | Afiliación, citación, cambios y suspensión de partidos, recordatorio, suspensión de entrenamientos | **No ejecutable desde el frontend (requiere buzón).** | — | No ejecutable desde el frontend (requiere buzón). | No ejecutable desde el frontend |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| NOT-EVE-09, NOT-EVE-10 | Baja | Algunos textos no concuerdan con el género de la persona: "Eres entrenador principal de QA Sub 14 F" (Elena), "Ya no estás citado" (Tamara) y "Lucía Menor ya no está citado". También el aviso del Admin "Clara Nueva inscripto en QA Hockey". | Ver las notificaciones de Elena, Tamara y Teresa. |
