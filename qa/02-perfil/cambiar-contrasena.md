# Cambiar la contraseña

**Objetivo:** demostrar que un usuario con sesión puede cambiar su contraseña indicando la actual, que la nueva
cumple los requisitos y es distinta, y que después del cambio la sesión sigue abierta (el frontend vuelve a entrar con
la contraseña nueva, porque el backend revoca las demás sesiones).

**Alcance:** sección "Contraseña" de `/profile`.
**Precondiciones:** `qa-recupero` con sesión (cuenta descartable).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 10/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PER-PWD-01 | P1 | Cambio correcto | Actual `QaParque.2026`, nueva y repetición `QaParque.2027`, "Cambiar contraseña". | "Cambiando…" y luego el aviso "Contraseña actualizada". La sesión sigue abierta: se puede navegar sin volver a entrar. Los campos quedan vacíos. | QaParque.2027 → QaParque.2026: botón "Cambiando…", aviso "Contraseña actualizada", los tres campos quedan vacíos y la sesión sigue (se navega a Mi afiliación sin login; el refresh token cambió porque la app vuelve a entrar sola). También se hizo antes 2026 → 2027 con el mismo resultado. | OK |
| PER-PWD-02 | P1 | La contraseña vieja ya no sirve | Cerrar sesión y entrar con `QaParque.2026`; luego con `QaParque.2027`. | La vieja da "Email o contraseña incorrectos."; la nueva entra. | Con la contraseña anterior: "Email o contraseña incorrectos."; con la nueva entra a /. | OK |
| PER-PWD-03 | P1 | Contraseña actual incorrecta | Actual `Equivocada.1`, nueva válida. | El error "La contraseña actual no es correcta." aparece en el campo "Contraseña actual". La contraseña no cambia. | El error "La contraseña actual no es correcta." aparece en el campo "Contraseña actual"; la contraseña no cambia. | OK |
| PER-PWD-04 | P2 | Nueva igual a la actual | Nueva = actual. | "Debe ser distinta de la actual". No se envía. | "Debe ser distinta de la actual" en Contraseña nueva; no se envía. | OK |
| PER-PWD-05 | P2 | Requisitos y repetición | Nueva `abc`; luego una válida con repetición distinta. | Lista de requisitos en vivo; "La contraseña no cumple los requisitos"; "Las contraseñas no coinciden". | Requisitos en vivo (con "abc" solo minúscula); "La contraseña no cumple los requisitos" y "Las contraseñas no coinciden". | OK |
| PER-PWD-06 | P2 | Campos vacíos | "Cambiar contraseña" sin completar nada. | "Introduce tu contraseña actual", "Crea una contraseña nueva", "Repite la contraseña nueva". | "Introduce tu contraseña actual", "Crea una contraseña nueva", "Repite la contraseña nueva". | OK |
| PER-PWD-07 | P2 | Cierra las otras sesiones | Con la misma cuenta abierta en otra ventana (B), cambiar la contraseña en A. En B, esperar 20 minutos y navegar. | B termina en `/login` cuando su token vence. A sigue con sesión. | Ejecutado como AUT-SES-12: la otra sesión se revoca (al vencer su token el refresh falla y se borran los tokens), pero **no termina en /login**: queda en la pantalla con sesión, vacía. La sesión donde se cambió sigue bien. | Falla |
| PER-PWD-08 | P3 | Mostrar las contraseñas | Tocar el ojo del campo "Contraseña actual". | Se ven los tres campos; el botón dice "Ocultar contraseñas". | Los tres campos pasan a texto y el botón dice "Ocultar contraseñas". | OK |
| PER-PWD-09 | P3 | Gestor de contraseñas | Con el gestor del navegador activo, cambiar la contraseña. | El navegador ofrece actualizar la contraseña guardada **para qa-recupero@parquesur.test** (no para un usuario vacío). | El navegador integrado no tiene gestor de contraseñas. Se verificó la estructura: hay un input oculto, de solo lectura, con autocomplete="username" y el email qa-recupero@parquesur.test, y los campos usan current-password / new-password. | No ejecutable desde el frontend |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| PER-PWD-07 | Media | La sesión de otro dispositivo se revoca bien al cambiar la contraseña, pero cuando su renovación falla la app no lleva al login (queda en la pantalla con sesión, vacía). Mismo hallazgo que AUT-SES-12. | Ver AUT-SES-12 en 01-autenticacion/sesion.md. |
