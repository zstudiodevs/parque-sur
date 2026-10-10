# Cambiar la contraseña

**Objetivo:** demostrar que un usuario con sesión puede cambiar su contraseña indicando la actual, que la nueva
cumple los requisitos y es distinta, y que después del cambio la sesión sigue abierta (el frontend vuelve a entrar con
la contraseña nueva, porque el backend revoca las demás sesiones).

**Alcance:** sección "Contraseña" de `/profile`.
**Precondiciones:** `qa-recupero` con sesión (cuenta descartable).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PER-PWD-01 | P1 | Cambio correcto | Actual `QaParque.2026`, nueva y repetición `QaParque.2027`, "Cambiar contraseña". | "Cambiando…" y luego el aviso "Contraseña actualizada". La sesión sigue abierta: se puede navegar sin volver a entrar. Los campos quedan vacíos. | | |
| PER-PWD-02 | P1 | La contraseña vieja ya no sirve | Cerrar sesión y entrar con `QaParque.2026`; luego con `QaParque.2027`. | La vieja da "Email o contraseña incorrectos."; la nueva entra. | | |
| PER-PWD-03 | P1 | Contraseña actual incorrecta | Actual `Equivocada.1`, nueva válida. | El error "La contraseña actual no es correcta." aparece en el campo "Contraseña actual". La contraseña no cambia. | | |
| PER-PWD-04 | P2 | Nueva igual a la actual | Nueva = actual. | "Debe ser distinta de la actual". No se envía. | | |
| PER-PWD-05 | P2 | Requisitos y repetición | Nueva `abc`; luego una válida con repetición distinta. | Lista de requisitos en vivo; "La contraseña no cumple los requisitos"; "Las contraseñas no coinciden". | | |
| PER-PWD-06 | P2 | Campos vacíos | "Cambiar contraseña" sin completar nada. | "Introduce tu contraseña actual", "Crea una contraseña nueva", "Repite la contraseña nueva". | | |
| PER-PWD-07 | P2 | Cierra las otras sesiones | Con la misma cuenta abierta en otra ventana (B), cambiar la contraseña en A. En B, esperar 20 minutos y navegar. | B termina en `/login` cuando su token vence. A sigue con sesión. | | |
| PER-PWD-08 | P3 | Mostrar las contraseñas | Tocar el ojo del campo "Contraseña actual". | Se ven los tres campos; el botón dice "Ocultar contraseñas". | | |
| PER-PWD-09 | P3 | Gestor de contraseñas | Con el gestor del navegador activo, cambiar la contraseña. | El navegador ofrece actualizar la contraseña guardada **para qa-recupero@parquesur.test** (no para un usuario vacío). | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
