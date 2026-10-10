# Sesión: persistencia, renovación, cierre y rutas protegidas

**Objetivo:** demostrar que la sesión sobrevive a una recarga y a que pase el tiempo (el token de acceso dura 15
minutos y se renueva solo), que cerrar sesión la termina de verdad y que las rutas protegidas exigen sesión, y las de
administración, el rol Admin.

**Alcance:** persistencia, renovación del token, cierre de sesión, guards (`authGuard`, `guestGuard`, `adminGuard`).
**Precondiciones:** personas registradas; `qa-admin` con rol Admin.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| AUT-SES-01 | P1 | La sesión sobrevive a una recarga | Entrar con `qa-individual`, ir a Mi perfil, recargar (F5). | Sigue en Mi perfil con los datos cargados, sin pasar por el login. | | |
| AUT-SES-02 | P1 | La sesión sobrevive a cerrar el navegador | Entrar, cerrar la pestaña, abrir otra a http://localhost:8080. | Entra directo a Inicio con la misma persona. (En incógnito, cerrar *todas* las ventanas borra la sesión: anotar.) | | |
| AUT-SES-03 | P1 | Renovación automática del token | Entrar con `qa-individual`. Dejar la app abierta **20 minutos** sin usarla. Luego navegar a Mi afiliación y a Notificaciones. | Las pantallas cargan sin errores ni vuelta al login (el token vencido se renueva solo). | | |
| AUT-SES-04 | P2 | Renovación tras recargar con el token vencido | Entrar, cerrar la pestaña, esperar 20 minutos y volver a abrir la app. | Entra directo con la sesión, sin pedir login. | | |
| AUT-SES-05 | P1 | Cerrar sesión | Menú de usuario (avatar en móvil, usuario al pie de la barra lateral en tablet/desktop) → "Cerrar sesión". | Vuelve a `/login`. El contador de notificaciones desaparece. Con el botón Atrás del navegador no se vuelve a ver contenido con sesión (redirige al login). | | |
| AUT-SES-06 | P2 | Cerrar sesión invalida el token de renovación | Entrar en dos ventanas con la **misma** persona (A y B). En A, cerrar sesión. En B, esperar 20 minutos y navegar. | B no se ve afectada al momento (cada ventana tiene su propio par de tokens). Anotar el comportamiento observado. Esperado: B sigue con sesión hasta que su propio token deja de renovarse. | | |
| AUT-SES-07 | P1 | Rutas con sesión, sin sesión | Sin sesión, abrir `/`, `/membership`, `/notifications`, `/admin`, `/coach`, `/matches/cualquier-id`. | Todas redirigen a `/login?returnUrl=…` con la ruta pedida. | | |
| AUT-SES-08 | P1 | Rutas de Admin sin el rol | Con `qa-individual`, abrir `/admin`, `/admin/memberships`, `/admin/sports`, `/admin/plans`, `/admin/enrollments`. | Todas redirigen a Inicio (`/`). La navegación no muestra Administración. | | |
| AUT-SES-09 | P2 | Pantallas de invitado con sesión | Con sesión, abrir `/login`, `/register`, `/forgot-password`. | Redirigen a Inicio. | | |
| AUT-SES-10 | P2 | Ruta inexistente | Abrir `/no-existe`. | Redirige a Inicio (con sesión) o al login (sin sesión). | | |
| AUT-SES-11 | P2 | La API no responde al abrir la app | Con sesión, activar Offline y recargar. Luego volver online y recargar. | Offline: la app no borra la sesión (no manda al login por la caída). Online: sigue con la misma sesión. | | |
| AUT-SES-12 | P2 | Sesión revocada desde otro lado | Entrar con `qa-recupero` en la ventana A. En la ventana B, con la misma cuenta, cambiar la contraseña (Mi perfil). Volver a A, esperar 20 minutos y navegar. | El cambio de contraseña revoca todos los tokens de renovación: A termina en `/login` cuando su token vence (no queda en un estado roto). | | |
| AUT-SES-13 | P3 | Rehidratación del nombre | Entrar, recargar en Inicio. | El saludo "Hola, {nombre}" y las iniciales del avatar aparecen sin parpadeos de datos de otra persona. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
