# Aprobar y rechazar solicitudes de afiliación

**Objetivo:** demostrar que el Admin revisa cada solicitud pendiente:
- Al **aprobarla** (pudiendo cambiar el plan) se aprueban todos sus miembros pendientes y se asignan los números de
  socio (titular primero).
- Al **rechazarla** se exige un motivo de hasta 500 caracteres, que el socio verá.

En los dos casos el titular recibe la notificación.

**Alcance:** cabecera de `/admin/memberships/:id` (Pendiente), `ApproveMembershipDialog`, `RejectDialog`.
**Precondiciones:** solicitudes pendientes de Teresa (con su grupo), Iván y Rodrigo.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ADM-APR-01 | P1 | Aprobar el grupo familiar | Detalle de Teresa → "Aprobar". | Diálogo "Aprobar afiliación": "Se aprobará junto con 7 miembros y se asignarán los números de socio", el plan preseleccionado (QA Familiar · $ 35.000) y el hint "El solicitado es QA Familiar". "Aprobar" → la afiliación pasa a "Activa"; los 7 miembros quedan "Activo" con su número (Teresa el más bajo, después en orden de alta); aparece "Aprobada {hoy}". | | |
| ADM-APR-02 | P1 | Notificación al titular y a los socios | Entrar como Teresa, Adrián y Tamara. | Teresa: "Tu afiliación fue aprobada". Adrián y Tamara: "Ya eres socio de Parque Sur" ("Se aprobó la afiliación de Teresa Titular…"). Las notificaciones llevan a Mi afiliación. | | |
| ADM-APR-03 | P1 | Aprobar cambiando el plan | `qa-plan` (descartable) pide QA Individual. Admin → detalle → "Aprobar" → elegir QA Bonificado → "Aprobar". | La afiliación queda Activa con **QA Bonificado** y cuota $ 0. `qa-plan` recibe "Tu afiliación fue aprobada" con "…con el plan QA Bonificado." | | |
| ADM-APR-04 | P1 | Aprobar el plan individual | Detalle de Iván → "Aprobar" con QA Individual. | Activa; Iván con número de socio. Notificación "Tu afiliación fue aprobada" con "Ya eres socio de Parque Sur con el plan QA Individual." | | |
| ADM-APR-05 | P1 | Rechazar con motivo | Detalle de Rodrigo → "Rechazar". | Diálogo "Rechazar solicitud". Sin motivo: "Indica el motivo". Con "Falta el apto físico" → "Rechazada"; en el detalle, "Motivo del rechazo: «Falta el apto físico»" y la fecha "Rechazada {hoy}". Rodrigo recibe "Tu solicitud de afiliación fue rechazada" con "Motivo: Falta el apto físico". | | |
| ADM-APR-06 | P2 | Límite del motivo | Motivo de 500 caracteres y luego de 501. | 500 se acepta; 501 → "Máximo 500 caracteres". | | |
| ADM-APR-07 | P2 | Acciones según el estado | Revisar la cabecera en cada estado. | Pendiente: Rechazar / Aprobar. Activa: Suspender / Cancelar. Suspendida: Reactivar / Cancelar. Rechazada, Retirada y Cancelada: sin acciones. | | |
| ADM-APR-08 | P2 | Aprobación concurrente | Abrir la misma solicitud pendiente en dos ventanas de Admin; aprobar en una y luego en la otra. | La segunda falla con "No se puede hacer esto en el estado actual de la afiliación." y no duplica números de socio. | | |
| ADM-APR-09 | P2 | Una retirada no se puede aprobar | El socio retira su solicitud mientras el Admin tiene el detalle abierto; el Admin toca "Aprobar". | Error de estado; al recargar, "Retirada" sin acciones. | | |
| ADM-APR-10 | P2 | Datos del detalle | Revisar el detalle de una afiliación activa. | Plan (tipo), Cuota mensual, Titular (edad · N.º de socio), Solicitada, Aprobada; los miembros con email o "Sin cuenta · N años", número y estado. | | |
| ADM-APR-11 | P3 | Afiliación inexistente | Abrir `/admin/memberships/00000000-0000-0000-0000-000000000000`. | "La afiliación no existe." con el enlace "Afiliaciones". | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
