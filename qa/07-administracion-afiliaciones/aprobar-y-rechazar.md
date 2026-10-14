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
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| ADM-APR-01 | P1 | Aprobar el grupo familiar | Detalle de Teresa → "Aprobar". | Diálogo "Aprobar afiliación": "Se aprobará junto con 7 miembros y se asignarán los números de socio", el plan preseleccionado (QA Familiar · $ 35.000) y el hint "El solicitado es QA Familiar". "Aprobar" → la afiliación pasa a "Activa"; los 7 miembros quedan "Activo" con su número (Teresa el más bajo, después en orden de alta); aparece "Aprobada {hoy}". | Diálogo "Aprobar afiliación": "Se aprobará junto con 7 miembros y se asignarán los números de socio.", plan "QA Familiar · Grupo familiar · $ 35.000", hint "El solicitado es QA Familiar". "Afiliación aprobada": Activa; los 7 miembros Activo con N.º 1 (Teresa) a N.º 7 en orden de alta; "Aprobada 11/10/2026". Observación: el selector ofrece también los planes individuales para un grupo de 7 miembros. | OK |
| ADM-APR-02 | P1 | Notificación al titular y a los socios | Entrar como Teresa, Adrián y Tamara. | Teresa: "Tu afiliación fue aprobada". Adrián y Tamara: "Ya eres socio de Parque Sur" ("Se aprobó la afiliación de Teresa Titular…"). Las notificaciones llevan a Mi afiliación. | Teresa: "Tu afiliación fue aprobada" ("Ya eres socio de Parque Sur con el plan QA Familiar."). Adrián y Tamara: "Ya eres socio de Parque Sur" ("Se aprobó la afiliación de Teresa Titular y ya formas parte del grupo."). | OK |
| ADM-APR-03 | P1 | Aprobar cambiando el plan | `qa-plan` (descartable) pide QA Individual. Admin → detalle → "Aprobar" → elegir QA Bonificado → "Aprobar". | La afiliación queda Activa con **QA Bonificado** y cuota $ 0. `qa-plan` recibe "Tu afiliación fue aprobada" con "…con el plan QA Bonificado." | Paula (qa-plan) pidió QA Individual; aprobada con QA Bonificado: Activa, cuota $ 0, N.º 9. Paula recibe "Tu afiliación fue aprobada" ("…con el plan QA Bonificado."). | OK |
| ADM-APR-04 | P1 | Aprobar el plan individual | Detalle de Iván → "Aprobar" con QA Individual. | Activa; Iván con número de socio. Notificación "Tu afiliación fue aprobada" con "Ya eres socio de Parque Sur con el plan QA Individual." | "Se aprobará junto con 1 miembro…"; Iván Activo con N.º 8. Notificación "Tu afiliación fue aprobada" ("Ya eres socio de Parque Sur con el plan QA Individual."). | OK |
| ADM-APR-05 | P1 | Rechazar con motivo | Detalle de Rodrigo → "Rechazar". | Diálogo "Rechazar solicitud". Sin motivo: "Indica el motivo". Con "Falta el apto físico" → "Rechazada"; en el detalle, "Motivo del rechazo: «Falta el apto físico»" y la fecha "Rechazada {hoy}". Rodrigo recibe "Tu solicitud de afiliación fue rechazada" con "Motivo: Falta el apto físico". | Diálogo "Rechazar solicitud" ("El socio verá el motivo en \"Mi afiliación\" y podrá volver a solicitar."). Sin motivo: "Indica el motivo". Con "Falta el apto físico": "Solicitud rechazada", estado "Rechazada", "Motivo del rechazo: «Falta el apto físico»" y "Rechazada 11/10/2026". Rodrigo recibe "Tu solicitud de afiliación fue rechazada" ("Motivo: Falta el apto físico"). | OK |
| ADM-APR-06 | P2 | Límite del motivo | Motivo de 500 caracteres y luego de 501. | 500 se acepta; 501 → "Máximo 500 caracteres". | 500 caracteres sin error; 501 → "Máximo 500 caracteres" (el campo tiene maxlength 500). | OK |
| ADM-APR-07 | P2 | Acciones según el estado | Revisar la cabecera en cada estado. | Pendiente: Rechazar / Aprobar. Activa: Suspender / Cancelar. Suspendida: Reactivar / Cancelar. Rechazada, Retirada y Cancelada: sin acciones. | Pendiente: Rechazar / Aprobar. Activa: Suspender / Cancelar. Suspendida: Reactivar / Cancelar. Rechazada, Retirada y Cancelada: sin acciones. | OK |
| ADM-APR-08 | P2 | Aprobación concurrente | Abrir la misma solicitud pendiente en dos ventanas de Admin; aprobar en una y luego en la otra. | La segunda falla con "No se puede hacer esto en el estado actual de la afiliación." y no duplica números de socio. | Rodrigo aprobado en otra pestaña (N.º 15). En la primera, "Aprobar" da "No se puede hacer esto en el estado actual de la afiliación." y al recargar sigue con N.º 15 (sin duplicar). | OK |
| ADM-APR-09 | P2 | Una retirada no se puede aprobar | El socio retira su solicitud mientras el Admin tiene el detalle abierto; el Admin toca "Aprobar". | Error de estado; al recargar, "Retirada" sin acciones. | Sergio retiró su solicitud desde otra pestaña mientras el Admin tenía el detalle abierto: al aprobar, "No se puede hacer esto en el estado actual de la afiliación.". | OK |
| ADM-APR-10 | P2 | Datos del detalle | Revisar el detalle de una afiliación activa. | Plan (tipo), Cuota mensual, Titular (edad · N.º de socio), Solicitada, Aprobada; los miembros con email o "Sin cuenta · N años", número y estado. | Plan (tipo), Cuota mensual con el desglose, Titular (edad · N.º), Solicitada, Aprobada; miembros con email o "Sin cuenta · N años", número y estado. Las fechas se ven en UTC (ver hallazgo de fechas en alta-en-ventanilla). | OK |
| ADM-APR-11 | P3 | Afiliación inexistente | Abrir `/admin/memberships/00000000-0000-0000-0000-000000000000`. | "La afiliación no existe." con el enlace "Afiliaciones". | "La afiliación no existe." con el enlace "Afiliaciones". | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| ADM-APR-01 | Baja (observación) | El selector de plan del diálogo "Aprobar afiliación" ofrece planes individuales para un grupo familiar con varios miembros; no se probó qué pasa si se elige. | Aprobar una afiliación familiar pendiente con miembros y abrir el selector de plan. |
