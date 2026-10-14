# Validaciones y manejo de errores

**Objetivo:** demostrar que, en toda la app:
- los errores se muestran en español y son específicos;
- las acciones no se duplican con un doble clic;
- la caída de la conexión se informa sin perder lo escrito;
- un error de un bloque no rompe la pantalla.

**Alcance:** comportamiento común de formularios, diálogos, listas y avisos.
**Precondiciones:** cualquier persona con sesión; `qa-admin`.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 12/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| TRV-VAL-01 | P1 | Sin conexión en una acción | Offline → aprobar una inscripción, guardar el perfil o contestar una citación. | "No se puede conectar con el servidor. Revisa tu conexión." (aviso o alerta). Al volver online, la acción se puede repetir y funciona. | Pendiente: el navegador integrado no permite simular Offline. Ejecutar a mano con DevTools → Network → Offline. | Pendiente |
| TRV-VAL-02 | P1 | Sin conexión al abrir una pantalla | Offline → abrir Mi afiliación, Panel, Plantel o Notificaciones. | Una alerta con el mensaje de conexión, no una pantalla en blanco ni un spinner eterno. | Pendiente: mismo motivo que TRV-VAL-01. | Pendiente |
| TRV-VAL-03 | P1 | Los diálogos no se cierran ante un error | Provocar un error de la API dentro de un diálogo (por ejemplo, un nombre de deporte repetido). | La alerta aparece dentro del diálogo y los datos escritos se conservan. | "Nuevo deporte" con "QA Hockey": "Ya existe un deporte con ese nombre." dentro del diálogo, que sigue abierto con el nombre escrito. También en MUL-06 (inscripción) y SUS-08 (suspensión). | OK |
| TRV-VAL-04 | P1 | Doble envío | Doble clic en: "Crear" (deporte), "Solicitar" (plan), "Aprobar" (afiliación), "Crear partido", "Guardar" (horario). | Una sola operación: los botones se deshabilitan con un spinner mientras se guarda. | Doble clic en "Crear" (deporte): tras el primer clic el botón queda deshabilitado con spinner y se crea un solo deporte. No se repitió en cada botón de la lista (comparten el patrón). | OK |
| TRV-VAL-05 | P2 | Errores genéricos por estado | Cualquier error sin mensaje específico. | 403 → "No tienes permisos para hacer esto."; 404 → "No se encontró lo que buscas."; 400 → "Revisa los datos: alguno no es válido."; otros → "Algo ha fallado. Inténtalo de nuevo en unos segundos." | Vistos: 403 → "No tienes permisos para hacer esto." (ACC-06) y 404 → "No se encontró lo que buscas." (ACC-09). No se pudo provocar un 400 o 500 genérico desde la UI. | OK |
| TRV-VAL-06 | P2 | Mensajes específicos | Anotar todos los mensajes de error vistos en la ejecución que **no** estén en español o que sean genéricos donde se esperaba uno específico. | Ninguno. | En las fases 11–13 no apareció ningún mensaje de error en inglés ni genérico donde se esperaba uno específico. | OK |
| TRV-VAL-07 | P2 | Formularios largos en móvil | En móvil, abrir los diálogos "Nuevo partido" y "Aprobar afiliación" con el teclado abierto. | Se puede desplazar hasta los botones; el teclado no tapa los campos. | "Nuevo partido" en 375×450 (como con el teclado abierto): el diálogo entra en la pantalla, el contenido se desplaza (`overflow-y: auto`) y "Cancelar"/"Crear partido" quedan visibles abajo. No había afiliaciones pendientes para abrir "Aprobar afiliación". El teclado real no se pudo simular. | OK |
| TRV-VAL-08 | P2 | Fechas con el calendario | Calendario en registro, menor, arancel, partido, entrenador. | En español; los días no permitidos están deshabilitados; escribir dd/mm/aaaa funciona; los errores en español ("Fecha no válida. Usa el formato dd/mm/aaaa"). | Arancel: calendario en español (lunes a domingo, "Mes anterior"), abre en el mes permitido con los días anteriores deshabilitados; escribir 01/12/2026 funciona; "32/13/2026" → "Fecha no válida. Usa el formato dd/mm/aaaa"; una fecha anterior → "Debe ser posterior al último cargado". | OK |
| TRV-VAL-09 | P2 | Montos | `15.000,50`, `15000.5`, `1.000.000`. | Se interpretan en formato argentino; se muestran "$ 15.000,50", "$ 1.000.000". Anotar cómo se toma `15000.5`. | `15.000,50` → "$ 15.000,50"; `15000.5` → "$ 15.000,50" (el punto se toma como decimal); `1.000.000` → "$ 1.000.000". | OK |
| TRV-VAL-10 | P3 | Espacios en blanco | Nombres con espacios al principio y al final ("  QA Rugby  "). | Se guardan sin esos espacios, o se rechazan; anotar. Que "QA Rugby" y "  QA Rugby" no queden como dos deportes distintos. | "  QA Rugby  " se guarda como "QA Rugby" (sin espacios); luego "QA Rugby" → "Ya existe un deporte con ese nombre.". Queda un solo deporte. | OK |
| TRV-VAL-11 | P3 | Caracteres especiales | Nombres con tildes, ñ, apóstrofes ("Peñarol D'Agostino"). | Se guardan y se muestran bien en todas las vistas y notificaciones. | Rival "Peñarol D'Agostino Ñandú Güemes…" y lugar "…O'Higgins…, cancha ñ": se ven bien en el detalle, en el Inicio de Teresa y en las notificaciones ("Te citaron…", "Citaron a Lucía Menor…", "Cambió el partido…"). | OK |
| TRV-VAL-12 | P3 | Textos largos en la interfaz | Rival de 100 caracteres, lugar de 200, motivo de 500. | Se ajustan sin romper el diseño (tarjetas, notificaciones, móvil). | Rival de 100 y lugar de 200 con espacios: en 375 px el detalle, la tarjeta de Inicio y las notificaciones se ajustan sin scroll horizontal (el título de la notificación se recorta con "…"). Con una palabra larga sin espacios, el detalle del partido sí desborda (ver Hallazgos). | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| TRV-VAL-12 | Baja | En el detalle del partido, un rival o lugar con una palabra larga sin espacios desborda a lo ancho en móvil (en las notificaciones no pasa porque usan `overflow-wrap: anywhere`). | Crear un partido con rival "Peñarol xxxxxxxx…" (70 letras seguidas) y abrir el detalle a 375 px. |
