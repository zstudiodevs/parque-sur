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
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ADM-LIS-01 | P1 | Pestaña Pendientes | Con 3 solicitudes pendientes (Teresa, Iván, Rodrigo), abrir Afiliaciones. | Vista "Pendientes" con el contador "3". Cada fila: titular y email, plan y "N miembros", badge "Pendiente" y la fecha de solicitud. Las más recientes primero. | | |
| ADM-LIS-02 | P1 | Abrir el detalle | Tocar una fila. | Abre `/admin/memberships/{id}` con el nombre del titular como título. | | |
| ADM-LIS-03 | P1 | Pestaña Todas y filtro de estado | "Todas" → Estado: Activa / Pendiente / Rechazada / Suspendida / Retirada / Cancelada / Todos. | Cada filtro muestra solo ese estado; "Todos" muestra todas. | | |
| ADM-LIS-04 | P1 | Búsqueda | Escribir `teresa`, luego `qa-individual@`, luego `zzz`. | Filtra al dejar de escribir (debounce), por nombre o email. Con `zzz`: "No hay afiliaciones que coincidan con la búsqueda." | | |
| ADM-LIS-05 | P2 | Búsqueda sin tildes ni mayúsculas | Buscar `TERESA` y `adrian` (Adrián es miembro, no titular). | `TERESA` encuentra la afiliación. Anotar si `adrian` encuentra la afiliación donde Adrián es miembro (comportamiento esperado: busca por el titular o por cualquier miembro, según la especificación). | | |
| ADM-LIS-06 | P1 | Con miembros pendientes | Con Benja Pendiente en la afiliación activa de Teresa (AFI-GRU-14): "Todas" → "Con miembros pendientes". | Solo aparece la de Teresa, con "· 1 por aprobar" y el badge "Miembros pendientes". Sin casos: "No hay miembros pendientes de aprobación." | | |
| ADM-LIS-07 | P2 | Badge de inscripciones pendientes | Con inscripciones pendientes en una afiliación activa. | La fila lleva el badge "Inscripciones pendientes". | | |
| ADM-LIS-08 | P1 | Filtros desde la URL | Abrir `/admin/memberships?view=all&status=Suspended` y `/admin/memberships?view=all&pendingMembers=true`. | La pantalla abre con esos filtros aplicados. | | |
| ADM-LIS-09 | P2 | Valores desconocidos en la URL | Abrir `/admin/memberships?view=xyz&status=Nada`. | Se ignoran: abre la vista por defecto (Pendientes) sin errores. | | |
| ADM-LIS-10 | P2 | Paginado | Si hay más afiliaciones que el tamaño de página (crear las que falten con la ventanilla o registrar cuentas descartables), recorrer las páginas. | El paginador en español ("Página siguiente", "1 – N de M"), sin selector de tamaño. | | |
| ADM-LIS-11 | P2 | Estado vacío de Pendientes | Sin solicitudes pendientes. | "No hay solicitudes pendientes." con el icono de tarea hecha. | | |
| ADM-LIS-12 | P3 | Cambiar el filtro no reescribe la URL | Entrar por una URL con filtros y cambiar el filtro en pantalla. | La URL no cambia (comportamiento esperado documentado). | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
