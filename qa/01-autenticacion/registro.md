# Registro de cuenta

**Objetivo:** demostrar que una persona puede crear su cuenta en dos pasos (acceso → datos personales), que el
formulario valida cada campo con mensajes en español antes de enviar, que no se puede repetir un email y que, al
terminar, la sesión queda iniciada.

**Alcance:** `/register`, validaciones del cliente, errores del servidor, inicio de sesión automático.
**Fuera de alcance:** confirmación por email (no existe todavía).
**Precondiciones:** entorno limpio (ver [entorno](../00-preparacion/entorno.md)). Personas de [datos de prueba](../00-preparacion/datos-de-prueba.md).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| AUT-REG-01 | P1 | Registro completo de una persona | 1. En `/login` tocar "Regístrate".<br>2. Paso 1: email `qa-admin@parquesur.test`, contraseña y repetición `QaParque.2026`, "Continuar".<br>3. Paso 2: datos de Ana Admin (ver datos de prueba), "Crear cuenta". | Indicador "Paso 1 de 2" → "Paso 2 de 2". Tras "Creando…" entra a la app (Inicio, "Hola, Ana"). El título de la pestaña pasa a "Inicio · Parque Sur". | | |
| AUT-REG-02 | P1 | Registrar el resto del elenco | Repetir AUT-REG-01 para cada persona de los datos de prueba (cerrar sesión entre una y otra). | Todas las cuentas se crean y cada una entra a su Inicio con su nombre. | | |
| AUT-REG-03 | P1 | Email ya registrado | Registrar de nuevo `qa-admin@parquesur.test` con datos válidos. | Al enviar el paso 2 aparece la alerta "Ya existe una cuenta con este email." y el formulario vuelve a marcar el campo email (vuelve al paso 1 o lo señala). No se crea otra cuenta. | | |
| AUT-REG-04 | P2 | Email igual con otras mayúsculas | Registrar `QA-Admin@ParqueSur.test`. | Se rechaza igual que AUT-REG-03 (el email no distingue mayúsculas). | | |
| AUT-REG-05 | P2 | Campos obligatorios del paso 1 | Tocar "Continuar" con todo vacío. | No avanza. Errores: "Introduce tu email", "Crea una contraseña", "Repite la contraseña". | | |
| AUT-REG-06 | P2 | Formato de email | Email `qa-admin@` y continuar. | "Introduce un email válido". No avanza. | | |
| AUT-REG-07 | P2 | Requisitos de la contraseña en vivo | Escribir de a poco `qaparque` → `Qaparque` → `Qaparque1` → `Qaparque1!`. | La lista "8+ caracteres / Una mayúscula / Una minúscula / Un número / Un símbolo" va marcando cada requisito con un tilde al cumplirse. Mientras falte alguno, al continuar: "La contraseña no cumple los requisitos". | | |
| AUT-REG-08 | P2 | Contraseñas distintas | Contraseña válida y repetición distinta. | "Las contraseñas no coinciden". No avanza. | | |
| AUT-REG-09 | P3 | Mostrar u ocultar la contraseña | Tocar el ojo del campo contraseña. | Se ve el texto en los dos campos; el botón cambia a "Ocultar contraseña". | | |
| AUT-REG-10 | P2 | Límites de nombre, apellidos y ciudad | En el paso 2: nombre de 2 letras, de 3, de 50 y de 51 (lo mismo para apellidos y ciudad). | 2 → "Mínimo 3 caracteres"; 3 y 50 → válidos; 51 → "Máximo 50 caracteres" (o el campo no deja escribir más). | | |
| AUT-REG-11 | P2 | Límites de dirección | Dirección de 4, 5, 100 y 101 caracteres. | 4 → "Mínimo 5 caracteres"; 5 y 100 → válidas; 101 → "Máximo 100 caracteres". | | |
| AUT-REG-12 | P2 | Teléfono argentino | País Argentina (por defecto). Probar:<br>a) área `011`<br>b) número `1523456789`<br>c) área `11` y número `2345678` (faltan dígitos)<br>d) área `11` y número `234567890` (sobran)<br>e) letras en el número. | a) "Sin el 0"<br>b) "Quita el 15"<br>c) "Falta 1 dígito"<br>d) "Sobra 1 dígito"<br>e) "Solo números". Con área `11` y número `23456789` es válido. Los hints dicen "Sin 0" y "Sin el 15". | | |
| AUT-REG-13 | P3 | Teléfono de otro país | País España (+34), sin área, número `612345678`. | El campo área no es obligatorio. Se registra bien (ver luego en Mi perfil que el país quedó en España). | | |
| AUT-REG-14 | P2 | Fecha de nacimiento | a) Escribir `31/02/2000`.<br>b) Elegir una fecha futura escribiéndola a mano.<br>c) Usar el calendario. | a) "Fecha no válida. Usa el formato dd/mm/aaaa"<br>b) "La fecha no puede ser futura"<br>c) El calendario abre en la vista de años, en español, y no deja elegir días futuros. | | |
| AUT-REG-15 | P2 | Género obligatorio | Dejar Género sin elegir y "Crear cuenta". | "Elige una opción". El hint dice "Para las categorías deportivas". | | |
| AUT-REG-16 | P2 | Volver al paso 1 sin perder datos | En el paso 2 completar algunos campos, "Atrás", luego "Continuar". | Los datos del paso 1 y del paso 2 siguen cargados. | | |
| AUT-REG-17 | P3 | Doble clic en "Crear cuenta" | Hacer doble clic rápido en "Crear cuenta". | El botón se deshabilita ("Creando…"); se crea una sola cuenta y no aparece ningún error de email repetido. | | |
| AUT-REG-18 | P2 | Sin conexión al registrar | Activar Offline en DevTools y enviar el paso 2. | Alerta "No se puede conectar con el servidor. Revisa tu conexión." Al volver online y reenviar, se registra. | | |
| AUT-REG-19 | P3 | Enlace a login | Tocar "Inicia sesión" en el pie. | Navega a `/login`. | | |
| AUT-REG-20 | P2 | Con sesión no se ve el registro | Con sesión iniciada, escribir `/register` en la barra de direcciones. | Redirige a Inicio (`/`). | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
