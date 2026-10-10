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
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| TRV-VAL-01 | P1 | Sin conexión en una acción | Offline → aprobar una inscripción, guardar el perfil o contestar una citación. | "No se puede conectar con el servidor. Revisa tu conexión." (aviso o alerta). Al volver online, la acción se puede repetir y funciona. | | |
| TRV-VAL-02 | P1 | Sin conexión al abrir una pantalla | Offline → abrir Mi afiliación, Panel, Plantel o Notificaciones. | Una alerta con el mensaje de conexión, no una pantalla en blanco ni un spinner eterno. | | |
| TRV-VAL-03 | P1 | Los diálogos no se cierran ante un error | Provocar un error de la API dentro de un diálogo (por ejemplo, un nombre de deporte repetido). | La alerta aparece dentro del diálogo y los datos escritos se conservan. | | |
| TRV-VAL-04 | P1 | Doble envío | Doble clic en: "Crear" (deporte), "Solicitar" (plan), "Aprobar" (afiliación), "Crear partido", "Guardar" (horario). | Una sola operación: los botones se deshabilitan con un spinner mientras se guarda. | | |
| TRV-VAL-05 | P2 | Errores genéricos por estado | Cualquier error sin mensaje específico. | 403 → "No tienes permisos para hacer esto."; 404 → "No se encontró lo que buscas."; 400 → "Revisa los datos: alguno no es válido."; otros → "Algo ha fallado. Inténtalo de nuevo en unos segundos." | | |
| TRV-VAL-06 | P2 | Mensajes específicos | Anotar todos los mensajes de error vistos en la ejecución que **no** estén en español o que sean genéricos donde se esperaba uno específico. | Ninguno. | | |
| TRV-VAL-07 | P2 | Formularios largos en móvil | En móvil, abrir los diálogos "Nuevo partido" y "Aprobar afiliación" con el teclado abierto. | Se puede desplazar hasta los botones; el teclado no tapa los campos. | | |
| TRV-VAL-08 | P2 | Fechas con el calendario | Calendario en registro, menor, arancel, partido, entrenador. | En español; los días no permitidos están deshabilitados; escribir dd/mm/aaaa funciona; los errores en español ("Fecha no válida. Usa el formato dd/mm/aaaa"). | | |
| TRV-VAL-09 | P2 | Montos | `15.000,50`, `15000.5`, `1.000.000`. | Se interpretan en formato argentino; se muestran "$ 15.000,50", "$ 1.000.000". Anotar cómo se toma `15000.5`. | | |
| TRV-VAL-10 | P3 | Espacios en blanco | Nombres con espacios al principio y al final ("  QA Rugby  "). | Se guardan sin esos espacios, o se rechazan; anotar. Que "QA Rugby" y "  QA Rugby" no queden como dos deportes distintos. | | |
| TRV-VAL-11 | P3 | Caracteres especiales | Nombres con tildes, ñ, apóstrofes ("Peñarol D'Agostino"). | Se guardan y se muestran bien en todas las vistas y notificaciones. | | |
| TRV-VAL-12 | P3 | Textos largos en la interfaz | Rival de 100 caracteres, lugar de 200, motivo de 500. | Se ajustan sin romper el diseño (tarjetas, notificaciones, móvil). | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
