# Varias sesiones a la vez y datos desactualizados

**Objetivo:** demostrar que, cuando dos personas trabajan sobre lo mismo, la app no deja estados inconsistentes:
- quien actúa sobre algo que ya cambió recibe un error claro;
- al recargar ve el estado real;
- las notificaciones mantienen al día a la otra parte.

**Alcance:** concurrencia vista desde la UI.
**Precondiciones:** dos ventanas o perfiles con distintas personas.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| TRV-MUL-01 | P1 | Dos Admin aprueban lo mismo | Ver ADM-APR-08. | La segunda aprobación falla con el error de estado; los números de socio no se duplican. | | |
| TRV-MUL-02 | P1 | El socio retira mientras el Admin revisa | Ver ADM-APR-09. | Error de estado al aprobar; al recargar, "Retirada". | | |
| TRV-MUL-03 | P1 | El titular quita a alguien mientras el Admin lo aprueba | Teresa suma un menor (queda pendiente); el Admin abre el detalle; Teresa lo quita; el Admin toca "Aprobar". | "No se puede hacer esto en el estado actual del miembro." | | |
| TRV-MUL-04 | P2 | El entrenador cambia la citación mientras alguien contesta | Elena saca a Tamara de la citación; Tamara, con la pantalla vieja, toca "Va". | "Ese jugador no está citado a este partido." Al recargar, el partido ya no la muestra citada (o no lo ve). | | |
| TRV-MUL-05 | P2 | Suspensión mientras se contesta | Elena suspende el partido; Tamara toca "Va" con la pantalla vieja. | "El partido está suspendido." | | |
| TRV-MUL-06 | P2 | Se cambia la categoría mientras se inscribe | El Admin desactiva una categoría mientras el socio tiene abierto el diálogo de inscripción con esa categoría elegida. | "Esa categoría o su deporte no están disponibles." | | |
| TRV-MUL-07 | P2 | Mismo usuario en móvil y desktop | Teresa en dos navegadores; marcar todas como leídas en uno. | El otro se pone al día (contador) al recargar o al llegar la próxima notificación. Anotar si se actualiza solo. | | |
| TRV-MUL-08 | P3 | Plan cambiado mientras se solicita | Ver AFI-SOL-12. | "Ese plan no está disponible." | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
