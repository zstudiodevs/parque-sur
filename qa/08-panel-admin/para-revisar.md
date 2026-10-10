# Panel: "Para revisar"

**Objetivo:** demostrar que el panel le dice al Admin cuánto tiene pendiente de revisar (afiliaciones, miembros e
inscripciones), resalta lo que tiene pendientes, muestra "Todo al día" cuando no hay nada y cada tarjeta lleva al
listado ya filtrado.

**Alcance:** sección "Para revisar" de `/admin`.
**Precondiciones:** `qa-admin`. Se ejecuta en distintos momentos del flujo (indicado en cada caso).

> **Punto de control A** (referencia para todo 08): después de ADM-APR-01…05, AFI-SOL-07 (Rodrigo vuelve a pedir),
> ADM-VEN-01 (Elena) y ADM-INS-01 (inscripciones aprobadas), y **antes** de ADM-MIE, ADM-CIC y ADM-INS-03 en adelante.
> En ese momento:
> - Afiliaciones activas: Teresa (7 miembros), Iván, Paula (`qa-plan`, QA Bonificado) y Elena.
> - Pendiente: la de Rodrigo.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PAN-REV-01 | P1 | Base vacía | Antes de cualquier solicitud, abrir el Panel. | "Todo al día: no hay solicitudes pendientes de revisar." | | |
| PAN-REV-02 | P1 | Afiliaciones pendientes | Con las solicitudes de Teresa, Iván y Rodrigo pendientes. | Tarjetas "Afiliaciones pendientes" = 3 (resaltada), "Miembros pendientes" = 0, "Inscripciones pendientes" = 0. Los miembros de una afiliación **pendiente** no cuentan como "Miembros pendientes". | | |
| PAN-REV-03 | P1 | Miembros pendientes de una afiliación activa | Con Benja Pendiente (AFI-GRU-14). | "Miembros pendientes" = 1, resaltada. Al tocarla abre `/admin/memberships` en "Todas", "Activa" y "Con miembros pendientes". | | |
| PAN-REV-04 | P1 | Inscripciones pendientes | Con las inscripciones pedidas en AFI-INS (antes de aprobarlas). | "Inscripciones pendientes" = cantidad pedida (por ejemplo 8). Al tocarla abre Inscripciones → Pendientes. | | |
| PAN-REV-05 | P1 | Punto de control A | Abrir el Panel en el punto A. | Afiliaciones pendientes = 1 (Rodrigo); Miembros pendientes = 0; Inscripciones pendientes = 0. Solo la primera resaltada. | | |
| PAN-REV-06 | P2 | Los pendientes de una afiliación suspendida no cuentan | Suspender a Iván con una inscripción pendiente (ADM-CIC-02). | "Inscripciones pendientes" no la cuenta (solo las de afiliaciones activas, que el Admin puede revisar). | | |
| PAN-REV-07 | P2 | Los números se actualizan | Aprobar algo en otra pestaña y volver al Panel (recargar o navegar). | Las cifras reflejan el cambio. | | |
| PAN-REV-08 | P2 | Error independiente | Activar Offline y recargar el Panel; volver online. | Cada tarjeta muestra "—" con el mensaje de error, sin romper el resto de la pantalla. Cada bloque falla por separado. | | |
| PAN-REV-09 | P3 | Esqueleto de carga | Con Network en "Slow 3G", recargar. | Las tarjetas muestran un esqueleto mientras cargan. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
