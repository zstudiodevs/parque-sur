# Crear un partido

**Objetivo:** demostrar que quien entrena hoy una categoría puede programar un partido:
- en el futuro, con rival, local o visitante, día, hora, presentación opcional anterior al inicio, lugar e
  indicaciones;
- citando en el mismo paso a los jugadores con inscripción activa, todos marcados por defecto.

Cada citado recibe un aviso.

**Alcance:** "Nuevo partido" en el plantel (`MatchDialog`), sección "Próximos partidos" del plantel.
**Precondiciones:** Elena entrena QA Primera F (Teresa, Tamara y Lucía activas) y QA Sub 14 F (Mía activa).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11-12/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAR-CRE-01 | P2 | Sin partidos | Elena → Plantel de QA Primera F. | "Próximos partidos": "No hay partidos programados. Crea uno para citar a los jugadores." | En el plantel de QA Primera M (Adrián, sin partidos): "No hay partidos programados. Crea uno para citar a los jugadores." (QA Primera F ya tenía partidos.) | OK |
| PAR-CRE-02 | P1 | Crear un partido completo | "Nuevo partido": rival `Club Atlético QA`, Local, día hoy+3, hora 15:00, presentación 14:00, lugar `Cancha 1`, indicaciones `Llevar camiseta azul`. Citados: los 3 marcados ("Citados (3 de 3)") → "Crear partido". | Navega al detalle del partido: "QA Hockey · QA Primera F", título "vs Club Atlético QA", la fecha ("Martes, 13 de octubre · 15:00", por ejemplo), "Presentación a las 14:00", "De local", "Cancha 1" y las indicaciones. "Citados": 3, cada uno "Sin responder"; resumen "0 van · 0 no · 3 sin responder". | Club Atlético QA, Local, 14/10 15:00, presentación 14:00, Cancha 1, "Llevar camiseta azul", "Citados (3 de 3)". Abre el detalle: "QA HOCKEY · QA PRIMERA F", "vs Club Atlético QA", "Miércoles, 14 de octubre · 15:00", "Presentación a las 14:00", "De local", "Cancha 1", indicaciones; "0 van · 0 no · 3 sin responder", los 3 "Sin responder". Pestaña "Partido · Parque Sur". | OK |
| PAR-CRE-03 | P1 | Avisos de la citación | Entrar como Teresa y como Tamara. | Tamara: "Te citaron: QA Primera F vs Club Atlético QA". Teresa: "Te citaron: …" (la suya) y "Citaron a Lucía Menor: …" (Lucía no tiene cuenta). Teresa **no** recibe el aviso de Tamara (Tamara tiene cuenta). Enlazan a `/matches/{id}`, con el icono de evento. | Tamara: "Te citaron: QA Primera F vs Club Atlético QA" ("QA Hockey · de local · miércoles 14/10 a las 15:00, presentación a las 14:00 en Cancha 1. Confirma si vas."). Teresa: la suya y "Citaron a Lucía Menor: …"; no la de Tamara. Icono event; enlazan a /matches/{id}. | OK |
| PAR-CRE-04 | P1 | Aparece en el plantel | Volver al plantel de QA Primera F. | "Próximos partidos" con la tarjeta: fecha corta ("Mar 13/10 · 15:00"), "QA Primera F vs Club Atlético QA", "QA Hockey · Local · Presentación 14:00 · Cancha 1" y el resumen "3 citados · 0 van · 0 no · 3 sin responder". | Tarjeta en el plantel: "Mié 14/10 · 15:00", "QA Primera F vs Club Atlético QA", "QA Hockey \| Local \| Presentación 14:00 \| Cancha 1" y "3 citados · 0 van · 0 no · 3 sin responder". | OK |
| PAR-CRE-05 | P1 | Partido en el pasado | Día hoy y hora una hora antes de la actual. | No se crea: "El partido tiene que ser en el futuro." El calendario no deja elegir días pasados ("El partido no puede ser en el pasado" si se escriben a mano). | Hoy a una hora ya pasada: "El partido tiene que ser en el futuro.". Con el día de ayer: "El partido no puede ser en el pasado" en el campo Día. | OK |
| PAR-CRE-06 | P1 | Presentación después del inicio | Hora 15:00, presentación 15:30. | "Tiene que ser antes del partido". | 15:00 con presentación 15:30: "Tiene que ser antes del partido". | OK |
| PAR-CRE-07 | P2 | Campos obligatorios y formato | Vaciar rival, día y hora; rival de 1 carácter; de 101; lugar de 201; indicaciones de 1001. | "Escribe el rival", "Elige el día", "Indica la hora", "El nombre del rival es demasiado corto." (o el límite en el campo), largo excesivo rechazado en cada campo. | Vacío: "Escribe el rival", "Elige el día", "Indica la hora". 1 carácter: "Al menos 2 caracteres". Rival 101, lugar 201 e indicaciones 1001: "Como máximo 100/200/1000 caracteres". | OK |
| PAR-CRE-08 | P1 | Crear sin citar a nadie | Partido para hoy+5 contra `Sin Citados QA`, "Ninguno" → crear. | Se crea; en el detalle: "Todavía no hay nadie citado." Nadie recibe avisos. | "Sin Citados QA" con "Citados (0 de 3)": se crea; el detalle dice "Todavía no hay nadie citado.". | OK |
| PAR-CRE-09 | P2 | "Todos" y "Ninguno" | Usar el botón del encabezado "Citados". | Alterna entre todos marcados y ninguno; el contador se actualiza. | El botón del encabezado alterna "Todos" / "Ninguno" y el contador "Citados (N de M)" se actualiza. | OK |
| PAR-CRE-10 | P2 | Visitante sin presentación ni lugar | Partido para hoy+7, Visitante, sin presentación ni lugar. | En el detalle "De visitante", sin las filas de presentación ni lugar. | "Visitante QA" el 18/10 sin presentación ni lugar: "De visitante" (icono de micro), sin las filas de presentación ni lugar. | OK |
| PAR-CRE-11 | P2 | Solo se cita a jugadores activos | Con "Clara Nueva" pendiente en QA Sub 14 F, "Nuevo partido" en ese plantel. | La lista de citables solo tiene a Mía (no a Clara). | El diálogo de QA Sub 14 F solo lista jugadoras con inscripción activa (Mía y las siete "Jugadora"); Clara, con la inscripción rechazada, no aparece. | OK |
| PAR-CRE-12 | P2 | Categoría sin jugadores activos | Asignar a Elena una categoría vacía (por ejemplo QA Sub 14 M B, si existe) y "Nuevo partido". | "La categoría todavía no tiene jugadores con inscripción activa." Se puede crear igual. | QA Mini (la entrena qa-admin, sin jugadores activos): "Citados (0 de 0)" y "La categoría todavía no tiene jugadores con inscripción activa." | OK |
| PAR-CRE-13 | P2 | Hora local | Crear un partido a las 23:30 de hoy+1. | En el detalle se ve 23:30 del día elegido (no corrido a otro día por UTC). | Partido el 13/10 a las 23:30: el detalle dice "Martes, 13 de octubre · 23:30" y la notificación "martes 13/10 a las 23:30" (no se corre de día). | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
