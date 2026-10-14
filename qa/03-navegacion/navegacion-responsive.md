# Navegación según el ancho y el perfil

**Objetivo:** demostrar que cada perfil (socio, entrenador, Admin) ve exactamente sus destinos y que la navegación se
adapta al ancho de pantalla:
- Móvil: barra superior y barra inferior.
- Tablet: rail compacto.
- Desktop: barra lateral expandida.

En los tres casos se marca el destino activo.

**Alcance:** `MainLayout`, barra superior, `<app-side-nav>`, `<app-bottom-bar>`, menú de usuario.
**Precondiciones:** `qa-individual` (socio), `qa-entrenador` asignada (después de 09) y `qa-admin`.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 10/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| NAV-RES-01 | P1 | Destinos de un socio (desktop) | `qa-individual`, ancho 1280. | La barra lateral muestra la marca, la sección "Mi cuenta" con Inicio, Mi afiliación y Mi perfil, "Notificaciones" al pie con el usuario debajo. No hay Administración ni Entrenador. | 1280 px, qa-individual: barra lateral de 256 px con la marca, "MI CUENTA" (Inicio, Mi afiliación, Mi perfil), "Notificaciones" y abajo el usuario (II, Iván Individual, email). Sin Administración ni Entrenador. | OK |
| NAV-RES-02 | P1 | Destinos del Admin (desktop) | `qa-admin`, ancho 1280. | Primero "Administración" (Panel, Afiliaciones, Inscripciones, Planes, Deportes), después "Mi cuenta". | qa-admin a 1280 px: "ADMINISTRACIÓN" (Panel, Afiliaciones, Inscripciones, Planes, Deportes) y después "MI CUENTA" (Inicio, Mi afiliación, Mi perfil, Notificaciones). | OK |
| NAV-RES-03 | P1 | Destinos de la entrenadora | `qa-entrenador` (asignada). | Aparece la sección "Entrenador" con "Mis categorías" entre Administración (si la tuviera) y Mi cuenta. Si se le quitan todas las asignaciones y vuelve a entrar, la sección desaparece. | Ejecutado en la fase 09: con asignaciones, Elena ve "Entrenador → Mis categorías" entre Administración (no la tiene) y Mi cuenta; Adrián pierde la sección al quitarle la única asignación. | OK |
| NAV-RES-04 | P1 | Móvil: barra superior e inferior | `qa-individual`, ancho 375. | Arriba: escudo + "Club Parque Sur", campana y avatar con las iniciales. Abajo, fija: Inicio, Afiliación, Perfil (etiquetas cortas). El contenido no queda tapado por la barra inferior al bajar hasta el final. | 375 px: barra superior con "CLUB Parque Sur", campana ("Notificaciones") y avatar "II" ("Menú de usuario"). Barra inferior fija (position: fixed, 72 px) con Inicio, Afiliación y Perfil. El contenido reserva 104 px abajo. Sin barra lateral. | OK |
| NAV-RES-05 | P1 | Móvil del Admin: menú "Más" | `qa-admin`, ancho 375. | Barra inferior: Panel, Afiliaciones, Inscripciones y "Más". "Más" abre un menú hacia arriba con Planes, Deportes, Inicio, Mi afiliación y Mi perfil. | Barra inferior del Admin: Panel, Afiliaciones, Inscripciones y "Más destinos". El menú abre hacia arriba con Planes, Deportes, Inicio, Mi afiliación y Mi perfil. | OK |
| NAV-RES-06 | P2 | "Más" marcado activo | En móvil, como Admin, ir a Deportes desde "Más". | "Más" se ve activo (la página actual está dentro de su menú). | Tras ir a Deportes desde "Más", el botón "Más" tiene la clase `active`. | OK |
| NAV-RES-07 | P1 | Tablet: rail compacto | `qa-admin`, ancho 768. | Rail de iconos con la etiqueta corta debajo; las secciones separadas por una línea; el título de cada sección no se ve (solo para lectores de pantalla). | 768 px: rail de 88 px con icono y etiqueta corta (Panel… Afiliación, Perfil, Avisos); los aria-label conservan la etiqueta completa. Los títulos "Administración" y "Mi cuenta" existen pero miden 1 px (solo para lectores de pantalla). La línea separadora no se pudo ver (sin capturas, ver nota). | OK |
| NAV-RES-08 | P1 | Destino activo | Navegar por todos los destinos. | El destino actual tiene la píldora indicadora y el icono relleno. Inicio (`/`) y Panel (`/admin`) solo se marcan en su ruta exacta (no al estar en `/admin/sports`, donde se marca Deportes). | En cada destino solo ese enlace tiene aria-current="page" e icono con FILL 1 (el resto `normal`). En /admin/sports solo Deportes (Panel no); en /admin solo Panel; en / solo Inicio. | OK |
| NAV-RES-09 | P2 | Menú de usuario | Tocar el avatar (móvil) o el usuario al pie (tablet/desktop). | Muestra nombre, apellido y email, "Mi perfil" y "Cerrar sesión". | El menú muestra "Iván Individual", el email, "Mi perfil" y "Cerrar sesión". | OK |
| NAV-RES-10 | P2 | Notificaciones en cada ancho | Revisar dónde está la entrada a Notificaciones. | Móvil: campana en la barra superior (no en la barra inferior). Tablet/desktop: destino "Notificaciones"/"Avisos" al pie de la barra lateral, encima del usuario, con el mismo contador. | Móvil: campana en la barra superior, no está en la inferior. Desktop: "Notificaciones" al pie de la barra lateral, encima del usuario. Tablet: "Avisos". | OK |
| NAV-RES-11 | P2 | Cambio de ancho en vivo | Con la app abierta, ir de 1280 a 768 y luego a 375. | La navegación cambia sin recargar y sin perder la pantalla actual. | Con la app abierta se cambió el ancho entre 1280, 768, 640 y 375: la navegación cambia sin recargar y la ruta se conserva. | OK |
| NAV-RES-12 | P2 | Títulos de pestaña | Recorrer cada pantalla. | Formato "Página · Parque Sur": Inicio, Mi perfil, Mi afiliación, Notificaciones, Mis categorías, Plantel, Partido, Panel, Deportes, Deporte, Planes, Plan, Afiliaciones, Afiliación, Inscripciones. | Todas las pantallas verificadas con el formato "… · Parque Sur", incluidos Deporte, Plan, Afiliación, Mis categorías, Plantel y Partido. | OK |
| NAV-RES-13 | P3 | Transiciones de ruta | Cambiar de pantalla varias veces en desktop. | Se anima solo el contenido; la barra lateral, la superior y la inferior quedan fijas, sin parpadeos. | Por CSS: la barra superior, la lateral y la inferior tienen view-transition-name propio (main-topbar, main-sidenav, main-bottom-bar) y el contenido no, así que solo se anima el contenido. No se pudo observar la animación (la página no dibuja con la ventana detrás de otra). | OK |
| NAV-RES-14 | P3 | Logo y marca | Revisar el escudo en la barra superior, el login y el favicon. | Escudo azul del club con sus huecos blancos visibles (no negros) en modo claro y oscuro. El favicon es el escudo azul. | Por CSS: `<app-club-logo>` es una placa blanca (border-radius 28 %) con el escudo en #003398 por mask-image de LOGO-PARQUE.svg (responde 200). El favicon.svg usa #ffffff y #003398. En la captura de la fase 01 (modo oscuro) el escudo se veía con la placa blanca. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
