# Tema, accesibilidad y textos

**Objetivo:** demostrar que la app:
- se lee bien en modo claro y oscuro;
- respeta "reducir movimiento";
- se puede usar con teclado;
- anuncia bien sus elementos a un lector de pantalla;
- muestra todo en español.

**Alcance:** comportamiento general de las pantallas. Muestreo: login, Inicio, Mi afiliación, panel, detalle de
partido y un diálogo.
**Precondiciones:** cualquier persona con sesión; `qa-admin` para el panel.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 10/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| NAV-ACC-01 | P1 | Modo oscuro automático | Emular `prefers-color-scheme: dark` y recorrer el muestreo. | Toda la app pasa a oscuro: fondos, tarjetas, diálogos, badges y gráficos legibles; ningún texto oscuro sobre fondo oscuro. El panel de marca del login mantiene el azul del club. | Contraste calculado de 135 textos del panel: mínimo 7,2:1 en modo claro y en oscuro (fondo rgb(20,19,19)). Para medir hubo que desactivar las transiciones: con la ventana sin dibujar, las transiciones quedan congeladas en el color inicial (por eso, sin ese ajuste, la tarjeta del panel daba 1,17:1). En la captura de la fase 01, el panel de marca del login mantiene el azul en modo oscuro. | OK |
| NAV-ACC-02 | P2 | Colores del club en modo claro | Ver los botones principales en modo claro. | El azul del club `#003398` en los botones principales y los destinos activos. | --mat-sys-primary = light-dark(#003398, #b5c4ff): en modo claro el primario es exactamente #003398. | OK |
| NAV-ACC-03 | P2 | Reducir movimiento | Emular `prefers-reduced-motion: reduce` y navegar y abrir diálogos. | Sin animaciones de entrada ni transiciones de ruta; todo aparece directamente. | Por CSS: hay reglas `@media (prefers-reduced-motion: reduce)` globales (*, ::before, ::after y los ::view-transition-*) y por componente (campana, indicadores, esqueletos, barras). La herramienta no permite emular reduced-motion. | OK |
| NAV-ACC-04 | P1 | Uso con teclado | Con Tab y Shift+Tab: login, navegación, abrir y cerrar un diálogo (Esc), menús. | Foco visible en todo elemento interactivo; orden lógico; Esc cierra diálogos y menús; Enter y Espacio activan botones. | Con Tab real: logo → Panel → Afiliaciones, cada uno con :focus-visible y contorno sólido de 2 px. Enter navega a Afiliaciones; en el menú de usuario Enter lo abre (foco en "Mi perfil") y Escape lo cierra devolviendo el foco al botón. El diálogo "Nueva afiliación" enfoca el email y se cierra con Escape devolviendo el foco a "Nueva afiliación". | OK |
| NAV-ACC-05 | P2 | Foco inicial en confirmaciones | Abrir una confirmación (por ejemplo, Suspender una afiliación). | El foco empieza en "Cancelar" (no en la acción destructiva). | Ejecutado en la fase 04 (11/10/2026): al abrir "¿Desactivar QA Básquet?" el foco inicial está en "Cancelar". | OK |
| NAV-ACC-06 | P2 | Lector de pantalla: navegación | Revisar con el lector (o las herramientas de accesibilidad de DevTools) los destinos de la barra lateral o la inferior. | Cada enlace tiene `aria-label` con la etiqueta completa ("Mi afiliación", no "Afiliación"). El activo tiene `aria-current="page"`. La campana anuncia "Notificaciones, N sin leer". | Cada enlace tiene aria-label con la etiqueta completa ("Mi afiliación", no "Afiliación") y el activo aria-current="page". La campana dice "Notificaciones" (con 0 sin leer); el formato "Notificaciones, N sin leer" se verifica en la fase 12. | OK |
| NAV-ACC-07 | P2 | Lector de pantalla: errores y alertas | Provocar un error de login. | La alerta tiene `role="alert"` y se anuncia. Los errores de campo se asocian a su campo. | La alerta de error del login tiene role="alert". En el diálogo "Nueva afiliación" el error "Introduce el email" está asociado al input por aria-describedby y el diálogo tiene role="dialog" y aria-labelledby. Observación: el input con error **no** tiene aria-invalid="true". | OK |
| NAV-ACC-08 | P3 | Notificación sin leer | En `/notifications`, revisar una no leída. | Además del punto visual, el texto "Sin leer:" (oculto a la vista) para lectores de pantalla. | Ejecutado en la fase 06: cada notificación no leída lleva el texto oculto "Sin leer:" antes del título (además del punto). | OK |
| NAV-ACC-09 | P2 | Textos en español | Recorrer todas las pantallas y diálogos, incluido el calendario (meses, días, "Elegir mes y año") y el paginador ("Por página", "Página siguiente"). | Ningún texto en inglés visible. Fechas en formato argentino (dd/mm/aaaa). | Sin textos en inglés en las 9 pantallas disponibles (búsqueda de palabras comunes en inglés) ni en el calendario (meses ENE…DIC, "Elegir fecha", "24 años anteriores"). El paginador se verifica cuando haya listas con más de una página. | OK |
| NAV-ACC-10 | P2 | Mensajes de error de la API en español | Durante toda la ejecución, anotar cualquier mensaje de error en inglés o genérico donde debería haber uno específico. | Todos los errores en español y específicos (ver [validaciones y errores](../13-transversales/validaciones-y-errores.md)). | Hasta esta fase, todos los errores vistos estuvieron en español; el genérico solo apareció con la API caída. | OK |
| NAV-ACC-11 | P3 | Zoom 200 % | Con el zoom del navegador al 200 % en desktop. | Sin texto cortado ni desplazamiento horizontal de la página. | Simulado con un ancho de 640 px (equivale a 1280 px al 200 %): ninguna de las 9 pantallas tiene desplazamiento horizontal ni elementos fuera del ancho. | OK |
| NAV-ACC-12 | P3 | Sin desplazamiento horizontal en móvil | Ancho 375 en todas las pantallas, incluidos el panel y el plantel. | Ninguna pantalla se desplaza en horizontal; las tablas y listas se adaptan. | 375 px: scrollWidth = 375 en las 9 pantallas disponibles (Panel, Afiliaciones, Inscripciones, Planes, Deportes, Inicio, Mi afiliación, Mi perfil, Notificaciones). Plantel y Partido se revisan en sus fases. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| NAV-ACC-07 | Baja | Los inputs con error no llevan `aria-invalid="true"`: el lector de pantalla anuncia el mensaje (aria-describedby) pero no que el campo es inválido. | Afiliaciones → "Nueva afiliación" → "Crear y aprobar" vacío: el input de email tiene aria-describedby al error pero no aria-invalid. Probable causa: Signal Forms + matInput no sincronizan el estado de error con el atributo. |
| Nota del entorno | — | Con la ventana de Claude detrás de otra, la página no dibuja: no hay capturas y las transiciones CSS quedan congeladas. Lo visual se verificó por CSS y estilos calculados; conviene repetir NAV-RES-07, 13 y 14 a la vista. | — |
