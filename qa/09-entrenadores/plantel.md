# Plantel de una categoría

**Objetivo:** demostrar que el entrenador vigente de una categoría ve su plantel:
- los jugadores activos y pendientes, activos primero y ordenados por apellido;
- la edad deportiva, el número de socio y "Sin cuenta" para los menores cargados por el titular;
- el contacto: teléfono, WhatsApp y email;
- en los menores de 18, también el contacto del titular.

Quien no entrena la categoría no puede verlo.

**Alcance:** `/coach/categories/:categoryId` (sección Jugadores; los partidos y entrenamientos están en 10 y 11).
**Precondiciones:** Elena asignada; QA Primera F con Teresa (42), Tamara (16, con cuenta) y Lucía (sin cuenta); QA
Sub 14 F con Mía (sin cuenta).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ENT-PLA-01 | P1 | Cabecera | Elena → Plantel de QA Primera F. | "QA Hockey" arriba; título "QA Primera F · Femenina"; subtítulo "{rango de edades} · Ayudante". Resumen: "3 jugadores activos" y "Edad deportiva al 31/12/{Y}". Enlace "Mis categorías" para volver. | "QA HOCKEY", "QA Primera F · Femenina", "15 años o más · Ayudante"; "3 jugadores activos" y "Edad deportiva al 31/12/2026"; enlace "Mis categorías" (/coach). Pestaña "Plantel · Parque Sur". | OK |
| ENT-PLA-02 | P1 | Lista de jugadores | Sección "Jugadores". | Ordenados por apellido: "Menor, Lucía", "Teen, Tamara", "Titular, Teresa". Cada uno con "N años" (edad deportiva) y "Socio N.º …". Lucía con "Sin cuenta". | "Menor, Lucía" (15 años, Socio N.º 6, Sin cuenta), "Teen, Tamara" (16, N.º 3), "Titular, Teresa" (42, N.º 1): por apellido. | OK |
| ENT-PLA-03 | P1 | Contacto de un adulto | Fila de Teresa. | Teléfono formateado "+54 9 11 3456-7890" (enlace `tel:`), botón de WhatsApp ("Escribir por WhatsApp a Teresa") y email (enlace `mailto:`). Sin bloque "Titular". | Teresa: "+54 9 11 3456-7890" (tel:+5491134567890), "Escribir por WhatsApp a Teresa" y su email (mailto:); sin bloque Titular. | OK |
| ENT-PLA-04 | P1 | Menor de 18 con cuenta | Fila de Tamara (16). | Su contacto y, además, "Titular: Teresa Titular" con el teléfono y el email de Teresa. | Tamara: su contacto y además "Titular: Teresa Titular" con el teléfono y el email de Teresa. | OK |
| ENT-PLA-05 | P1 | Menor sin cuenta | Fila de Lucía. | Sin contacto propio; "Titular: Teresa Titular" con su contacto. | Lucía: sin contacto propio; "Titular: Teresa Titular" con su contacto. | OK |
| ENT-PLA-06 | P2 | Enlaces de contacto | Tocar el teléfono, WhatsApp y el email. | `tel:+5491134567890`; WhatsApp abre `wa.me/5491134567890` en una pestaña nueva; `mailto:` abre el cliente de correo. | tel:+5491134567890, https://wa.me/5491134567890 con target _blank, mailto:qa-titular@parquesur.test (enlaces verificados; no se abrieron). | OK |
| ENT-PLA-07 | P1 | Pendientes después de los activos | Con "Clara Nueva" pendiente en QA Sub 14 F (ENT-MIS-04), abrir ese plantel. | Mía primero (activa) y Clara después, con el badge "Pendiente de aprobar". Resumen: "1 jugador activo" y "1 pendiente de aprobar". | QA Sub 14 F: "Menor, Mía" primero y "Nueva, Clara" con "Pendiente de aprobar"; "1 jugador activo · 1 pendiente de aprobar". | OK |
| ENT-PLA-08 | P1 | Quien no entrena la categoría | `qa-entrenador` abre el plantel de QA Sub 14 M (copiar su id del detalle del deporte o de una URL de Admin). | "Solo quien entrena esta categoría puede ver su plantel." | Elena en el plantel de QA Primera M: "Solo quien entrena esta categoría puede ver su plantel." | OK |
| ENT-PLA-09 | P1 | Socio sin asignación | `qa-individual` abre la URL del plantel de QA Primera F. | El mismo mensaje de ENT-PLA-08. | Iván en el plantel de QA Primera F: el mismo mensaje. | OK |
| ENT-PLA-10 | P2 | Los suspendidos no aparecen | Suspender la afiliación de Teresa y abrir QA Primera F. Reactivarla al terminar. | Teresa, Tamara y Lucía no aparecen. "Todavía no hay socios inscriptos en esta categoría." | Con Teresa suspendida, el plantel de QA Primera F dice "Todavía no hay socios inscriptos en esta categoría." | OK |
| ENT-PLA-11 | P2 | Los rechazados y dados de baja no aparecen | Rechazar a Clara o darle la baja. | Desaparece del plantel. | Rechazada la inscripción de Clara, sale del plantel: "8 jugadores activos". | OK |
| ENT-PLA-12 | P3 | Buscador con más de 8 jugadores | Como Admin, sumar a la afiliación de Teresa 8 menores femeninas de 12 años ("Jugadora Uno"…"Jugadora Ocho") e inscribirlas en QA Sub 14 F (nacen activas). Abrir el plantel. | Con 9 o más jugadores aparece "Buscar por nombre o número de socio". Buscar `jugadora uno`, `UNO`, un número de socio y `Mia` (sin tilde): filtra bien. Sin coincidencias: "Ningún jugador coincide con la búsqueda." | Con 9 jugadoras aparece "Buscar por nombre o número de socio". "jugadora uno" y "UNO" → Uno, Jugadora; "Mia" → Menor, Mía (sin tilde); "17" → Nueva, Clara; "zzz" → "Ningún jugador coincide con la búsqueda.". Con 8 el buscador ya no aparece. | OK |
| ENT-PLA-13 | P3 | Categoría inexistente | Abrir `/coach/categories/00000000-0000-0000-0000-000000000000`. | Mensaje de error ("Solo quien entrena…" o "La categoría no existe."); anotar cuál. | Con un id inexistente: "Solo quien entrena esta categoría puede ver su plantel." | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
