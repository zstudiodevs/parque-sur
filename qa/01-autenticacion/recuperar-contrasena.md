# Recuperar la contraseña

**Objetivo:** demostrar que quien olvidó su contraseña puede pedir un enlace sin que la pantalla revele si la cuenta
existe, y que la pantalla para elegir la contraseña nueva valida los requisitos y trata los enlaces inválidos.

**Alcance:** `/forgot-password` y `/reset-password`.
**Fuera de alcance (criterio solo frontend):** recibir el email y abrir el enlace real. Los casos que lo necesitan
quedan como **No ejecutable desde el frontend (requiere buzón)**, diseñados por si se habilita el buzón.
**Precondiciones:** `qa-recupero` registrada.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 10/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| AUT-REC-01 | P1 | Pedir el enlace | En `/login` tocar "¿Olvidaste tu contraseña?", escribir `qa-recupero@parquesur.test`, "Enviar enlace". | "Enviando…" y luego la pantalla "Revisa tu email": "Si hay una cuenta con **qa-recupero@parquesur.test**, te mandamos un enlace… Vale por una hora." más el aviso de spam. | Pantalla "Revisa tu email": "Si hay una cuenta con qa-recupero@parquesur.test, te mandamos un enlace para elegir una contraseña nueva. Vale por una hora." y el aviso de spam. | OK |
| AUT-REC-02 | P1 | No revela si la cuenta existe | Repetir con `nadie@parquesur.test`. | La **misma** pantalla "Revisa tu email" (mismo texto, mismo tiempo de respuesta aproximado). Ningún error. | Con nadie@parquesur.test, la misma pantalla y el mismo texto. Tiempo hasta verla: 61 ms (inexistente) contra 62 ms (existente). | OK |
| AUT-REC-03 | P2 | El email escrito en el login pasa a la pantalla | En `/login` escribir `qa-recupero@parquesur.test` en Email y tocar "¿Olvidaste tu contraseña?". | La URL lleva `?email=…` y el campo aparece precargado. | El enlace lleva a /forgot-password?email=qa-recupero@parquesur.test y el campo aparece precargado. Título "Recuperar contraseña · Parque Sur". | OK |
| AUT-REC-04 | P2 | Validaciones | a) "Enviar enlace" vacío.<br>b) Email `abc`. | a) "Introduce tu email"<br>b) "Introduce un email válido". No se envía nada. | a) "Introduce tu email"; b) "Introduce un email válido". | OK |
| AUT-REC-05 | P3 | "Usar otro email" | En "Revisa tu email" tocar "Usar otro email". | Vuelve al formulario para escribir otro email. | Vuelve a "¿Olvidaste tu contraseña?" con el email anterior cargado. | OK |
| AUT-REC-06 | P3 | Volver al login | Tocar "Volver a iniciar sesión" y, en el formulario, "Inicia sesión". | Navegan a `/login`. | "Volver a iniciar sesión" lleva a /login; "Inicia sesión" del formulario apunta a /login. | OK |
| AUT-REC-07 | P2 | Pedir dos veces seguidas | Pedir el enlace para `qa-recupero` dos veces en menos de 2 minutos. | Las dos veces se ve "Revisa tu email" (el límite de un envío cada 2 minutos no se nota en la pantalla). | Dos pedidos seguidos para qa-recupero: las dos veces "Revisa tu email", sin errores. | OK |
| AUT-REC-08 | P1 | Pantalla sin token | Abrir `/reset-password` sin parámetros. | Muestra "El enlace no sirve" con "Pedir otro enlace" (lleva a `/forgot-password`) e "Inicia sesión". | "El enlace no sirve" con "Pedir otro enlace" (/forgot-password) e "Inicia sesión" (/login). Título "Contraseña nueva · Parque Sur". | OK |
| AUT-REC-09 | P1 | Token inválido | Abrir `/reset-password?token=inventado`, elegir una contraseña válida y "Guardar contraseña". | Pasa a "El enlace no sirve" ("No es válido, ya se usó o venció…"). | Con token=inventado y una contraseña válida, pasa a "El enlace no sirve" ("No es válido, ya se usó o venció…"). | OK |
| AUT-REC-10 | P2 | Requisitos en la pantalla de la contraseña nueva | En `/reset-password?token=inventado` escribir contraseñas que no cumplen o no coinciden. | Lista de requisitos en vivo; errores "La contraseña no cumple los requisitos" y "Las contraseñas no coinciden" antes de enviar. | Requisitos en vivo; "La contraseña no cumple los requisitos" y "Las contraseñas no coinciden" antes de enviar. | OK |
| AUT-REC-11 | P1 | Usar el enlace real | Abrir el enlace del email, elegir `QaParque.2027`, "Guardar contraseña". | **No ejecutable desde el frontend (requiere buzón).** Esperado: "Contraseña cambiada" → "Iniciar sesión". La contraseña vieja ya no sirve y la nueva sí. | Requiere el buzón (criterio solo frontend). | No ejecutable desde el frontend |
| AUT-REC-12 | P2 | El enlace sirve una sola vez | Volver a usar el mismo enlace. | **No ejecutable desde el frontend (requiere buzón).** Esperado: "El enlace no sirve". | Requiere el buzón. | No ejecutable desde el frontend |
| AUT-REC-13 | P2 | El enlace vence a la hora | Usar un enlace pedido hace más de 1 hora. | **No ejecutable desde el frontend (requiere buzón).** Esperado: "El enlace no sirve". | Requiere el buzón. | No ejecutable desde el frontend |
| AUT-REC-14 | P2 | Cierra las sesiones abiertas | Con una ventana con sesión de `qa-recupero`, usar el enlace en otra. | **No ejecutable desde el frontend (requiere buzón).** Esperado: la ventana abierta pierde la sesión cuando su token vence. | Requiere el buzón. | No ejecutable desde el frontend |
| AUT-REC-15 | P3 | Contraseña que no cumple con el enlace real | Con un enlace real, enviar una contraseña que el servidor rechace. | **No ejecutable desde el frontend (requiere buzón).** Esperado: "La contraseña nueva no cumple los requisitos." y el enlace sigue sirviendo. | Requiere el buzón. | No ejecutable desde el frontend |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
