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
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| NAV-ACC-01 | P1 | Modo oscuro automático | Emular `prefers-color-scheme: dark` y recorrer el muestreo. | Toda la app pasa a oscuro: fondos, tarjetas, diálogos, badges y gráficos legibles; ningún texto oscuro sobre fondo oscuro. El panel de marca del login mantiene el azul del club. | | |
| NAV-ACC-02 | P2 | Colores del club en modo claro | Ver los botones principales en modo claro. | El azul del club `#003398` en los botones principales y los destinos activos. | | |
| NAV-ACC-03 | P2 | Reducir movimiento | Emular `prefers-reduced-motion: reduce` y navegar y abrir diálogos. | Sin animaciones de entrada ni transiciones de ruta; todo aparece directamente. | | |
| NAV-ACC-04 | P1 | Uso con teclado | Con Tab y Shift+Tab: login, navegación, abrir y cerrar un diálogo (Esc), menús. | Foco visible en todo elemento interactivo; orden lógico; Esc cierra diálogos y menús; Enter y Espacio activan botones. | | |
| NAV-ACC-05 | P2 | Foco inicial en confirmaciones | Abrir una confirmación (por ejemplo, Suspender una afiliación). | El foco empieza en "Cancelar" (no en la acción destructiva). | | |
| NAV-ACC-06 | P2 | Lector de pantalla: navegación | Revisar con el lector (o las herramientas de accesibilidad de DevTools) los destinos de la barra lateral o la inferior. | Cada enlace tiene `aria-label` con la etiqueta completa ("Mi afiliación", no "Afiliación"). El activo tiene `aria-current="page"`. La campana anuncia "Notificaciones, N sin leer". | | |
| NAV-ACC-07 | P2 | Lector de pantalla: errores y alertas | Provocar un error de login. | La alerta tiene `role="alert"` y se anuncia. Los errores de campo se asocian a su campo. | | |
| NAV-ACC-08 | P3 | Notificación sin leer | En `/notifications`, revisar una no leída. | Además del punto visual, el texto "Sin leer:" (oculto a la vista) para lectores de pantalla. | | |
| NAV-ACC-09 | P2 | Textos en español | Recorrer todas las pantallas y diálogos, incluido el calendario (meses, días, "Elegir mes y año") y el paginador ("Por página", "Página siguiente"). | Ningún texto en inglés visible. Fechas en formato argentino (dd/mm/aaaa). | | |
| NAV-ACC-10 | P2 | Mensajes de error de la API en español | Durante toda la ejecución, anotar cualquier mensaje de error en inglés o genérico donde debería haber uno específico. | Todos los errores en español y específicos (ver [validaciones y errores](../13-transversales/validaciones-y-errores.md)). | | |
| NAV-ACC-11 | P3 | Zoom 200 % | Con el zoom del navegador al 200 % en desktop. | Sin texto cortado ni desplazamiento horizontal de la página. | | |
| NAV-ACC-12 | P3 | Sin desplazamiento horizontal en móvil | Ancho 375 en todas las pantallas, incluidos el panel y el plantel. | Ninguna pantalla se desplaza en horizontal; las tablas y listas se adaptan. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
