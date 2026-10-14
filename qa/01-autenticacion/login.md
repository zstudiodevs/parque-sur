# Inicio de sesión

**Objetivo:** demostrar que solo entra quien da un email y contraseña correctos, que el error no revela cuál de los dos
falló y que cada perfil aterriza donde corresponde: el Admin en el panel, el entrenador en sus categorías y el resto
en Inicio, respetando `returnUrl`.

**Alcance:** `/login`, destino tras el login, `returnUrl`.
**Precondiciones:** personas registradas (AUT-REG-02). `qa-admin` con rol Admin asignado. Para AUT-LOG-06,
`qa-entrenador` asignada como entrenadora (se ejecuta después de 09-entrenadores).

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 10/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| AUT-LOG-01 | P1 | Login de un socio | `qa-individual` / `QaParque.2026`, "Entrar". | El botón muestra "Entrando…". Entra a Inicio (`/`) con "Hola, Iván". | Entra a / con "Hola, Iván" y la pestaña "Inicio · Parque Sur". | OK |
| AUT-LOG-02 | P1 | Contraseña incorrecta | `qa-individual` con `Incorrecta.1`. | Alerta "Email o contraseña incorrectos." Sigue en `/login`. | Alerta "Email o contraseña incorrectos."; sigue en /login. | OK |
| AUT-LOG-03 | P1 | Email inexistente | `nadie@parquesur.test` con cualquier contraseña. | El mismo mensaje que AUT-LOG-02 (no revela si la cuenta existe). | El mismo mensaje que con la contraseña incorrecta. | OK |
| AUT-LOG-04 | P2 | Campos vacíos o email mal escrito | a) "Entrar" con todo vacío.<br>b) Email `qa-admin`. | a) "Introduce tu email" e "Introduce tu contraseña"; no se llama al servidor.<br>b) "Introduce un email válido". | a) "Introduce tu email" e "Introduce tu contraseña", sin ninguna petición al servidor (0 XHR). b) "Introduce un email válido". | OK |
| AUT-LOG-05 | P1 | El Admin aterriza en el panel | Login de `qa-admin` (ya con el rol). | Entra a `/admin` (Panel). La navegación muestra la sección Administración. | qa-admin (con el rol) aterriza en /admin ("Panel · Parque Sur"). La navegación: Administración (Panel, Afiliaciones, Inscripciones, Planes, Deportes) y luego Mi cuenta. | OK |
| AUT-LOG-06 | P2 | La entrenadora aterriza en sus categorías | Login de `qa-entrenador` (asignada en 09). | Entra a `/coach` (Mis categorías). | Ejecutado en la fase 09: Elena (entrenadora, no Admin) entra a /coach. | OK |
| AUT-LOG-07 | P1 | `returnUrl` hacia una ruta interna | Sin sesión, abrir `http://localhost:8080/profile`. Iniciar sesión con `qa-individual`. | Primero redirige a `/login?returnUrl=%2Fprofile`. Tras el login, abre Mi perfil. | /profile sin sesión → /login?returnUrl=%2Fprofile; tras el login abre Mi perfil. | OK |
| AUT-LOG-08 | P2 | `returnUrl` externo se ignora | Abrir `/login?returnUrl=https://example.com` y entrar. | No sale de la app: va al destino por defecto (Inicio o el panel según el rol). | Con returnUrl=https://example.com entra a / ("Hola, Iván") sin salir de localhost:8080. | OK |
| AUT-LOG-09 | P2 | `returnUrl=/` en el Admin | Abrir `/login?returnUrl=/` y entrar con `qa-admin`. | Aterriza en `/admin` (con `returnUrl` `/` se usa el destino por rol). | /login?returnUrl=/ con qa-admin → /admin. | OK |
| AUT-LOG-10 | P3 | Rol recién asignado | Tras asignar Admin a `qa-admin` con la sesión abierta, recargar la página sin cerrar sesión. | Mientras no se renueve el token puede no ver Administración. Tras cerrar sesión y volver a entrar, la ve. Anotar el comportamiento observado. | No se pudo observar: el rol se asignó antes del primer login de la prueba. Se cubre al quitar y volver a dar el rol en TRV-ACC-06. | Bloqueado |
| AUT-LOG-11 | P2 | Enter envía el formulario | Completar los campos y pulsar Enter en la contraseña. | Inicia sesión igual que con el botón. | Enviar el formulario desde el campo contraseña (equivalente a Enter, con requestSubmit) inicia sesión igual. | OK |
| AUT-LOG-12 | P3 | Enlaces de la pantalla | Tocar "Regístrate" y "¿Olvidaste tu contraseña?". | Navegan a `/register` y `/forgot-password`. | "Regístrate" abre /register; "¿Olvidaste tu contraseña?" abre /forgot-password (con ?email= si había email escrito). | OK |
| AUT-LOG-13 | P3 | Diseño por ancho | Ver `/login` en móvil, tablet y desktop. | Móvil: pantalla completa. Tablet: tarjeta sobre fondo de marca difuminado. Desktop: pantalla partida con el panel de marca (escudo, "CLUB / Parque Sur"). | Capturas a 375, 768 y 1280 de ancho: móvil a pantalla completa con cabecera compacta; tablet con la tarjeta sobre fondo azul difuminado; desktop con la pantalla partida, el panel de marca (escudo, "CLUB / Parque Sur", "Te damos la bienvenida.") a la izquierda y el formulario a la derecha. Se vio en modo oscuro (sigue el sistema). | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
