# Listado de afiliaciones: vistas, filtros, búsqueda y paginado

**Objetivo:** demostrar que el Admin encuentra rápido lo que tiene que revisar:
- pestaña Pendientes con su contador y Todas con el filtro de estado;
- "Con miembros pendientes";
- búsqueda por nombre o email;
- paginado en español;
- los filtros también llegan por la URL desde el panel.

**Alcance:** `/admin/memberships`.
**Precondiciones:** afiliaciones del elenco en varios estados (pendientes, activas, rechazada, suspendida).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ADM-LIS-01 | P1 | Pestaña Pendientes | Con 3 solicitudes pendientes (Teresa, Iván, Rodrigo), abrir Afiliaciones. | Vista "Pendientes" con el contador "3". Cada fila: titular y email, plan y "N miembros", badge "Pendiente" y la fecha de solicitud. Las más recientes primero. | Vista "Pendientes" con el contador 3. Filas (más recientes primero): Rodrigo Rechazado, Iván Individual (QA Individual · 1 miembro) y Teresa Titular (QA Familiar · 7 miembros; el menor quitado no cuenta), cada una con email, badge "Pendiente" y "11/10/2026". | OK |
| ADM-LIS-02 | P1 | Abrir el detalle | Tocar una fila. | Abre `/admin/memberships/{id}` con el nombre del titular como título. | Tocar una fila abre /admin/memberships/{id} con el nombre del titular como título y el badge de estado. | OK |
| ADM-LIS-03 | P1 | Pestaña Todas y filtro de estado | "Todas" → Estado: Activa / Pendiente / Rechazada / Suspendida / Retirada / Cancelada / Todos. | Cada filtro muestra solo ese estado; "Todos" muestra todas. | Opciones: Todos, Pendiente, Activa, Suspendida, Rechazada, Retirada, Cancelada. Cada filtro muestra solo ese estado (Activa: Elena, Iván, Teresa; Cancelada: Rita, Paula; Retirada: Rita, Adrián, Sergio; Rechazada: Rodrigo; Suspendida: ninguna). | OK |
| ADM-LIS-04 | P1 | Búsqueda | Escribir `teresa`, luego `qa-individual@`, luego `zzz`. | Filtra al dejar de escribir (debounce), por nombre o email. Con `zzz`: "No hay afiliaciones que coincidan con la búsqueda." | "teresa" → Teresa; "qa-individual@" → Iván; "zzz" → "No hay afiliaciones que coincidan con la búsqueda.". | OK |
| ADM-LIS-05 | P2 | Búsqueda sin tildes ni mayúsculas | Buscar `TERESA` y `adrian` (Adrián es miembro, no titular). | `TERESA` encuentra la afiliación. Anotar si `adrian` encuentra la afiliación donde Adrián es miembro (comportamiento esperado: busca por el titular o por cualquier miembro, según la especificación). | "TERESA" encuentra a Teresa (sin distinguir mayúsculas). **Sí distingue tildes**: "adrian" e "ivan" no encuentran nada, mientras que "adrián" encuentra la afiliación de Adrián y también la de Teresa (busca en todos los miembros). | Falla |
| ADM-LIS-06 | P1 | Con miembros pendientes | Con Benja Pendiente en la afiliación activa de Teresa (AFI-GRU-14): "Todas" → "Con miembros pendientes". | Solo aparece la de Teresa, con "· 1 por aprobar" y el badge "Miembros pendientes". Sin casos: "No hay miembros pendientes de aprobación." | Con Lila pendiente en la afiliación activa de Teresa, "Con miembros pendientes" muestra a Teresa ("10 miembros · 1 por aprobar", badge "Miembros pendientes"), pero **también la solicitud pendiente de Rodrigo** (1 miembro, Pendiente). Desde el panel no pasa, porque el enlace agrega el estado Activa. | Falla |
| ADM-LIS-07 | P2 | Badge de inscripciones pendientes | Con inscripciones pendientes en una afiliación activa. | La fila lleva el badge "Inscripciones pendientes". | La fila de Iván (con QA Pádel pendiente) lleva el badge "Inscripciones pendientes". | OK |
| ADM-LIS-08 | P1 | Filtros desde la URL | Abrir `/admin/memberships?view=all&status=Suspended` y `/admin/memberships?view=all&pendingMembers=true`. | La pantalla abre con esos filtros aplicados. | ?view=all&status=Cancelled abre "Todas" con Estado = Cancelada (Rita, Paula); ?view=all&pendingMembers=true abre con la casilla marcada. | OK |
| ADM-LIS-09 | P2 | Valores desconocidos en la URL | Abrir `/admin/memberships?view=xyz&status=Nada`. | Se ignoran: abre la vista por defecto (Pendientes) sin errores. | ?view=xyz&status=Nada abre la vista Pendientes, sin errores. | OK |
| ADM-LIS-10 | P2 | Paginado | Si hay más afiliaciones que el tamaño de página (crear las que falten con la ventanilla o registrar cuentas descartables), recorrer las páginas. | El paginador en español ("Página siguiente", "1 – N de M"), sin selector de tamaño. | Hay 10 afiliaciones y la página admite más: no aparece el paginador. No se generaron afiliaciones extra para forzarlo. | Bloqueado |
| ADM-LIS-11 | P2 | Estado vacío de Pendientes | Sin solicitudes pendientes. | "No hay solicitudes pendientes." con el icono de tarea hecha. | Sin solicitudes pendientes: "No hay solicitudes pendientes." con el icono de tarea hecha. | OK |
| ADM-LIS-12 | P3 | Cambiar el filtro no reescribe la URL | Entrar por una URL con filtros y cambiar el filtro en pantalla. | La URL no cambia (comportamiento esperado documentado). | Entrando por ?view=all&status=Cancelled y cambiando el estado a Activa, la URL sigue igual. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| ADM-LIS-05 | Media | La búsqueda distingue tildes: "adrian" o "ivan" no encuentran a Adrián ni a Iván. | Afiliaciones → Todas → buscar `ivan`. Esperado: encontrar a "Iván Individual" (el buscador del plantel sí ignora tildes). |
| ADM-LIS-06 | Baja | "Con miembros pendientes" incluye afiliaciones pendientes (la solicitud de Rodrigo), no solo las activas con miembros por aprobar. | Afiliaciones → Todas → Estado "Todos" → marcar "Con miembros pendientes" con una solicitud pendiente cargada. |
