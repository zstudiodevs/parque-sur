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
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| NAV-RES-01 | P1 | Destinos de un socio (desktop) | `qa-individual`, ancho 1280. | La barra lateral muestra la marca, la sección "Mi cuenta" con Inicio, Mi afiliación y Mi perfil, "Notificaciones" al pie con el usuario debajo. No hay Administración ni Entrenador. | | |
| NAV-RES-02 | P1 | Destinos del Admin (desktop) | `qa-admin`, ancho 1280. | Primero "Administración" (Panel, Afiliaciones, Inscripciones, Planes, Deportes), después "Mi cuenta". | | |
| NAV-RES-03 | P1 | Destinos de la entrenadora | `qa-entrenador` (asignada). | Aparece la sección "Entrenador" con "Mis categorías" entre Administración (si la tuviera) y Mi cuenta. Si se le quitan todas las asignaciones y vuelve a entrar, la sección desaparece. | | |
| NAV-RES-04 | P1 | Móvil: barra superior e inferior | `qa-individual`, ancho 375. | Arriba: escudo + "Club Parque Sur", campana y avatar con las iniciales. Abajo, fija: Inicio, Afiliación, Perfil (etiquetas cortas). El contenido no queda tapado por la barra inferior al bajar hasta el final. | | |
| NAV-RES-05 | P1 | Móvil del Admin: menú "Más" | `qa-admin`, ancho 375. | Barra inferior: Panel, Afiliaciones, Inscripciones y "Más". "Más" abre un menú hacia arriba con Planes, Deportes, Inicio, Mi afiliación y Mi perfil. | | |
| NAV-RES-06 | P2 | "Más" marcado activo | En móvil, como Admin, ir a Deportes desde "Más". | "Más" se ve activo (la página actual está dentro de su menú). | | |
| NAV-RES-07 | P1 | Tablet: rail compacto | `qa-admin`, ancho 768. | Rail de iconos con la etiqueta corta debajo; las secciones separadas por una línea; el título de cada sección no se ve (solo para lectores de pantalla). | | |
| NAV-RES-08 | P1 | Destino activo | Navegar por todos los destinos. | El destino actual tiene la píldora indicadora y el icono relleno. Inicio (`/`) y Panel (`/admin`) solo se marcan en su ruta exacta (no al estar en `/admin/sports`, donde se marca Deportes). | | |
| NAV-RES-09 | P2 | Menú de usuario | Tocar el avatar (móvil) o el usuario al pie (tablet/desktop). | Muestra nombre, apellido y email, "Mi perfil" y "Cerrar sesión". | | |
| NAV-RES-10 | P2 | Notificaciones en cada ancho | Revisar dónde está la entrada a Notificaciones. | Móvil: campana en la barra superior (no en la barra inferior). Tablet/desktop: destino "Notificaciones"/"Avisos" al pie de la barra lateral, encima del usuario, con el mismo contador. | | |
| NAV-RES-11 | P2 | Cambio de ancho en vivo | Con la app abierta, ir de 1280 a 768 y luego a 375. | La navegación cambia sin recargar y sin perder la pantalla actual. | | |
| NAV-RES-12 | P2 | Títulos de pestaña | Recorrer cada pantalla. | Formato "Página · Parque Sur": Inicio, Mi perfil, Mi afiliación, Notificaciones, Mis categorías, Plantel, Partido, Panel, Deportes, Deporte, Planes, Plan, Afiliaciones, Afiliación, Inscripciones. | | |
| NAV-RES-13 | P3 | Transiciones de ruta | Cambiar de pantalla varias veces en desktop. | Se anima solo el contenido; la barra lateral, la superior y la inferior quedan fijas, sin parpadeos. | | |
| NAV-RES-14 | P3 | Logo y marca | Revisar el escudo en la barra superior, el login y el favicon. | Escudo azul del club con sus huecos blancos visibles (no negros) en modo claro y oscuro. El favicon es el escudo azul. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
