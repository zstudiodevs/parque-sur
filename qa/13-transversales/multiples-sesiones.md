# Varias sesiones a la vez y datos desactualizados

**Objetivo:** demostrar que, cuando dos personas trabajan sobre lo mismo, la app no deja estados inconsistentes:
- quien actúa sobre algo que ya cambió recibe un error claro;
- al recargar ve el estado real;
- las notificaciones mantienen al día a la otra parte.

**Alcance:** concurrencia vista desde la UI.
**Precondiciones:** dos ventanas o perfiles con distintas personas.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 12/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| TRV-MUL-01 | P1 | Dos Admin aprueban lo mismo | Ver ADM-APR-08. | La segunda aprobación falla con el error de estado; los números de socio no se duplican. | Cubierto por ADM-APR-08 (OK): "No se puede hacer esto en el estado actual de la afiliación." y sin número de socio duplicado. | OK |
| TRV-MUL-02 | P1 | El socio retira mientras el Admin revisa | Ver ADM-APR-09. | Error de estado al aprobar; al recargar, "Retirada". | Cubierto por ADM-APR-09 (OK). | OK |
| TRV-MUL-03 | P1 | El titular quita a alguien mientras el Admin lo aprueba | Teresa suma un menor (queda pendiente); el Admin abre el detalle; Teresa lo quita; el Admin toca "Aprobar". | "No se puede hacer esto en el estado actual del miembro." | Teresa suma a "Concu Rrencia" (pendiente); el Admin abre el detalle; Teresa lo quita ("Concu ya no está en el grupo"); el Admin toca "Aprobar": "No se puede hacer esto en el estado actual del miembro." | OK |
| TRV-MUL-04 | P2 | El entrenador cambia la citación mientras alguien contesta | Elena saca a Tamara de la citación; Tamara, con la pantalla vieja, toca "Va". | "Ese jugador no está citado a este partido." Al recargar, el partido ya no la muestra citada (o no lo ve). | Elena saca a Tamara de "Tiempo Real QA"; Tamara, con la pantalla vieja, toca "Va": "Ese jugador no está citado a este partido.". Al recargar: "Este partido no es de una categoría tuya ni tiene citado a nadie de tu grupo." (la pantalla vieja no se actualiza sola tras el error). | OK |
| TRV-MUL-05 | P2 | Suspensión mientras se contesta | Elena suspende el partido; Tamara toca "Va" con la pantalla vieja. | "El partido está suspendido." | Elena suspende el partido; Tamara toca "Va" con la pantalla vieja: "El partido está suspendido." | OK |
| TRV-MUL-06 | P2 | Se cambia la categoría mientras se inscribe | El Admin desactiva una categoría mientras el socio tiene abierto el diálogo de inscripción con esa categoría elegida. | "Esa categoría o su deporte no están disponibles." | Teresa con el diálogo de inscripción de Benja (QA Mini elegida); el Admin desactiva QA Mini; "Inscribir": "Esa categoría o su deporte no están disponibles." dentro del diálogo, con lo elegido conservado. QA Mini reactivada. | OK |
| TRV-MUL-07 | P2 | Mismo usuario en móvil y desktop | Teresa en dos navegadores; marcar todas como leídas en uno. | El otro se pone al día (contador) al recargar o al llegar la próxima notificación. Anotar si se actualiza solo. | Teresa en dos sesiones; "Marcar todas como leídas" en una: la otra no se actualiza sola (sigue en 1). Con la siguiente notificación sube a 2 cuando el real es 1; al recargar muestra 1 (ver Hallazgos). | OK |
| TRV-MUL-08 | P3 | Plan cambiado mientras se solicita | Ver AFI-SOL-12. | "Ese plan no está disponible." | Cubierto por AFI-SOL-12 (OK): "Ese plan no está disponible." | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| TRV-MUL-07 | Baja | Con la misma cuenta en dos sesiones, marcar todas como leídas en una no actualiza la otra; al llegar la siguiente notificación, la otra suma 1 sobre el valor viejo (muestra 2 cuando el real es 1). Solo se corrige al recargar. | Teresa en dos navegadores: marcar todas en uno, generar una notificación y comparar contadores. |
| TRV-MUL-04, TRV-MUL-05 | Baja | Tras el error por estado viejo ("no está citado", "está suspendido"), el detalle del partido no se recarga: sigue ofreciendo "Va"/"No va" hasta recargar. | Ver los casos. |
