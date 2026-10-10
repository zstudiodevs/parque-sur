# Permisos sobre los partidos

**Objetivo:** demostrar quién puede hacer qué con un partido:
- **gestiona** quien entrena hoy la categoría, o un Admin;
- **ve** además quien tiene a alguien de su grupo citado;
- **contesta** el jugador o su titular;
- el resto recibe un mensaje claro, sin datos del partido.

**Alcance:** detalle `/matches/:id` abierto por URL directa con distintas personas.
**Precondiciones:** el partido de PAR-CRE-02 (QA Primera F) y su URL.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAR-PER-01 | P1 | Ajeno al partido | `qa-individual` abre la URL del partido. | "Este partido no es de una categoría tuya ni tiene citado a nadie de tu grupo." Sin datos del partido. | | |
| PAR-PER-02 | P1 | Sin afiliación | `qa-sin-afiliacion` abre la URL. | El mismo mensaje. | | |
| PAR-PER-03 | P1 | Partido inexistente | Abrir `/matches/00000000-0000-0000-0000-000000000000`. | "El partido no existe." | | |
| PAR-PER-04 | P1 | Ver sin gestionar | Tamara abre la URL. | Ve el partido completo y los citados, sin "Editar", "Citación" ni "Suspender". Contesta solo por ella. | | |
| PAR-PER-05 | P1 | Ex entrenadora | Quitar a Elena de QA Primera F (Admin) y que abra la URL. Volver a asignarla al terminar. | Pierde la gestión: o no lo ve ("Este partido no es de una categoría tuya…") o lo ve sin acciones. Anotar. | | |
| PAR-PER-06 | P2 | Entrenador de otra categoría | Asignar a Adrián a QA Sub 14 M y que abra la URL (QA Primera F). Quitarlo al terminar. | No puede gestionar: el mensaje de acceso o la vista sin acciones (no tiene a nadie citado). | | |
| PAR-PER-07 | P2 | Ayudante y principal gestionan igual | Elena es Ayudante en QA Primera F. | Tiene las mismas acciones que tendría como Principal. | | |
| PAR-PER-08 | P2 | Crear sin entrenar la categoría | Un Admin que no entrena, ¿desde dónde crea un partido? | No hay una pantalla de Admin para crear partidos: solo desde el plantel, que exige entrenar la categoría. Anotar como observación. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
