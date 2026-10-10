# Inicio de sesión

**Objetivo:** demostrar que solo entra quien da un email y contraseña correctos, que el error no revela cuál de los dos
falló y que cada perfil aterriza donde corresponde: el Admin en el panel, el entrenador en sus categorías y el resto
en Inicio, respetando `returnUrl`.

**Alcance:** `/login`, destino tras el login, `returnUrl`.
**Precondiciones:** personas registradas (AUT-REG-02). `qa-admin` con rol Admin asignado. Para AUT-LOG-06,
`qa-entrenador` asignada como entrenadora (se ejecuta después de 09-entrenadores).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| AUT-LOG-01 | P1 | Login de un socio | `qa-individual` / `QaParque.2026`, "Entrar". | El botón muestra "Entrando…". Entra a Inicio (`/`) con "Hola, Iván". | | |
| AUT-LOG-02 | P1 | Contraseña incorrecta | `qa-individual` con `Incorrecta.1`. | Alerta "Email o contraseña incorrectos." Sigue en `/login`. | | |
| AUT-LOG-03 | P1 | Email inexistente | `nadie@parquesur.test` con cualquier contraseña. | El mismo mensaje que AUT-LOG-02 (no revela si la cuenta existe). | | |
| AUT-LOG-04 | P2 | Campos vacíos o email mal escrito | a) "Entrar" con todo vacío.<br>b) Email `qa-admin`. | a) "Introduce tu email" e "Introduce tu contraseña"; no se llama al servidor.<br>b) "Introduce un email válido". | | |
| AUT-LOG-05 | P1 | El Admin aterriza en el panel | Login de `qa-admin` (ya con el rol). | Entra a `/admin` (Panel). La navegación muestra la sección Administración. | | |
| AUT-LOG-06 | P2 | La entrenadora aterriza en sus categorías | Login de `qa-entrenador` (asignada en 09). | Entra a `/coach` (Mis categorías). | | |
| AUT-LOG-07 | P1 | `returnUrl` hacia una ruta interna | Sin sesión, abrir `http://localhost:8080/profile`. Iniciar sesión con `qa-individual`. | Primero redirige a `/login?returnUrl=%2Fprofile`. Tras el login, abre Mi perfil. | | |
| AUT-LOG-08 | P2 | `returnUrl` externo se ignora | Abrir `/login?returnUrl=https://example.com` y entrar. | No sale de la app: va al destino por defecto (Inicio o el panel según el rol). | | |
| AUT-LOG-09 | P2 | `returnUrl=/` en el Admin | Abrir `/login?returnUrl=/` y entrar con `qa-admin`. | Aterriza en `/admin` (con `returnUrl` `/` se usa el destino por rol). | | |
| AUT-LOG-10 | P3 | Rol recién asignado | Tras asignar Admin a `qa-admin` con la sesión abierta, recargar la página sin cerrar sesión. | Mientras no se renueve el token puede no ver Administración. Tras cerrar sesión y volver a entrar, la ve. Anotar el comportamiento observado. | | |
| AUT-LOG-11 | P2 | Enter envía el formulario | Completar los campos y pulsar Enter en la contraseña. | Inicia sesión igual que con el botón. | | |
| AUT-LOG-12 | P3 | Enlaces de la pantalla | Tocar "Regístrate" y "¿Olvidaste tu contraseña?". | Navegan a `/register` y `/forgot-password`. | | |
| AUT-LOG-13 | P3 | Diseño por ancho | Ver `/login` en móvil, tablet y desktop. | Móvil: pantalla completa. Tablet: tarjeta sobre fondo de marca difuminado. Desktop: pantalla partida con el panel de marca (escudo, "CLUB / Parque Sur"). | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
