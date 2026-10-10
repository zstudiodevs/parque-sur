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
| | | |

| ID | Prio | Evento (disparado en) | Destinatario esperado | Título esperado | Enlace | Obtenido | Estado |
|---|---|---|---|---|---|---|---|
| NOT-EVE-01 | P1 | Afiliación aprobada (ADM-APR-01) | Titular + socios con cuenta aprobados con ella | "Tu afiliación fue aprobada" / "Ya eres socio de Parque Sur" | `/membership` | | |
| NOT-EVE-02 | P1 | Alta en ventanilla (ADM-VEN-01) | La persona | "Ya eres socio de Parque Sur" | `/membership` | | |
| NOT-EVE-03 | P1 | Afiliación rechazada (ADM-APR-05) | Titular | "Tu solicitud de afiliación fue rechazada" (cuerpo: "Motivo: …") | `/membership` | | |
| NOT-EVE-04 | P1 | Suspendida / reactivada / cancelada (ADM-CIC) | Los socios con cuenta que siguen en el grupo | "Tu afiliación está suspendida" / "Tu afiliación se reactivó" / "Tu afiliación fue dada de baja" | `/membership` | | |
| NOT-EVE-05 | P1 | Miembro sumado (AFI-GRU, ADM-MIE-03) | El miembro (si tiene cuenta) y el titular, salvo quien actuó | "Te sumaron al grupo de …" / "Se sumó … a tu grupo" | `/membership` | | |
| NOT-EVE-06 | P1 | Miembro aprobado / rechazado (ADM-MIE) | El miembro (si tiene cuenta) y el titular | "Ya formas parte del grupo" / "Se aprobó a …"; "No se aprobó tu incorporación" / "No se aprobó a …" | `/membership` | | |
| NOT-EVE-07 | P1 | Miembro quitado (ADM-MIE-05) | El miembro y el titular | "Ya no formas parte del grupo de …" / "… ya no forma parte de tu grupo" | `/membership` | | |
| NOT-EVE-08 | P1 | Inscripción: alta por Admin, aprobada, rechazada, baja por Admin, cambio de categoría (ADM-INS) | El socio, o el titular si es un menor sin cuenta | "Nueva inscripción a …" / "Inscripción a … aprobada" / "… rechazada" / "Baja de …" / "Cambio de categoría en …" | `/membership` | | |
| NOT-EVE-09 | P1 | Entrenador asignado / quitado (ENT-ASI) | El entrenador | "Eres {principal/ayudante} de …" / "Terminó tu asignación en …" | `/coach` | | |
| NOT-EVE-10 | P1 | Citación / baja de la citación (PAR-CRE, PAR-CIT) | El citado o, si es un menor sin cuenta, su titular | "Te citaron: …" / "Citaron a {nombre}: …"; "Ya no estás citado: …" / "{nombre} ya no está citado: …" | `/matches/{id}` | | |
| NOT-EVE-11 | P1 | Partido cambiado / suspendido (PAR-EDI) | Los citados (o titulares) | "Cambió el partido: …" / "Se suspendió el partido: …" | `/matches/{id}` | | |
| NOT-EVE-12 | P1 | Recordatorio (PAR-REC) | Los citados que no dijeron que no van | "Mañana: …" / "Hoy: …" / "Mañana juega {nombre}: …" | `/matches/{id}` | | |
| NOT-EVE-13 | P1 | Horario nuevo / cambiado / quitado (TRN-HOR) | Jugadores de la categoría o su titular; uno por destinatario | "Nuevo horario de entrenamiento: …" / "Cambió el horario…" / "Se quitó un horario…" | `/` | | |
| NOT-EVE-14 | P1 | Entrenamiento suspendido / restablecido (TRN-SUS) | Ídem | "Se suspende el entrenamiento: …" / "Se vuelve a entrenar: …" | `/` | | |
| NOT-EVE-15 | P1 | Pedidos del socio (solicitar afiliación, sumar miembro a una pendiente, pedir inscripción) | **Nadie** del club: los Admin no reciben avisos de pedidos nuevos | — | — | | |
| NOT-EVE-16 | P2 | Quien actúa no se avisa | Teresa da de baja una inscripción propia; Elena edita un partido | Ni Teresa ni Elena reciben el aviso de su propia acción | — | | |
| NOT-EVE-17 | P2 | Textos largos | Rechazo con un motivo de 500 caracteres | La notificación se ve completa o recortada sin romper el diseño (el cuerpo se recorta a 500) | — | | |
| NOT-EVE-18 | P3 | Fecha del partido en el aviso | Revisar el cuerpo de una citación | La fecha en la hora del club: "sábado 17/10 a las 15:00, de local" (o similar) | — | | |
| NOT-EVE-19 | P3 | Emails de los avisos importantes | Afiliación, citación, cambios y suspensión de partidos, recordatorio, suspensión de entrenamientos | **No ejecutable desde el frontend (requiere buzón).** | — | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
