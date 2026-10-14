# Deportes (administración)

**Objetivo:** demostrar que el Admin puede crear, renombrar, desactivar y reactivar deportes, que los nombres no se
repiten (sin distinguir mayúsculas), que un deporte nunca se borra y que los inactivos solo los ve el Admin: no se
ofrecen para inscribirse.

**Alcance:** `/admin/sports` y la cabecera de `/admin/sports/:id`.
**Precondiciones:** `qa-admin` con el rol, base sin deportes.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| DEP-DEP-01 | P2 | Estado vacío | Abrir Deportes sin ninguno cargado. | "Todavía no hay deportes activos. Crea el primero para cargar sus categorías y aranceles." | "Todavía no hay deportes activos. Crea el primero para cargar sus categorías y aranceles." | OK |
| DEP-DEP-02 | P1 | Crear un deporte | "Nuevo deporte", nombre `QA Hockey`, "Crear". | Se cierra el diálogo y QA Hockey aparece en la grilla con "Categorías: 0" (o equivalente) y "Arancel: Sin arancel". | Se crea QA Hockey y **la app abre directamente su detalle** (/admin/sports/{id}) en lugar de quedarse en la grilla. Al volver, la grilla lo muestra con "Categorías 0" y "Arancel Sin arancel". Comportamiento razonable, distinto de lo previsto. | OK |
| DEP-DEP-03 | P1 | Crear el segundo deporte | Crear `QA Básquet`. | Aparecen los dos deportes. | QA Básquet creado (también abre su detalle). Los dos aparecen en la grilla. | OK |
| DEP-DEP-04 | P1 | Nombre repetido | Crear `qa hockey`. | Error en el diálogo: "Ya existe un deporte con ese nombre." El diálogo queda abierto. | "qa hockey": alerta en el diálogo "Ya existe un deporte con ese nombre." y el diálogo queda abierto. | OK |
| DEP-DEP-05 | P2 | Límites del nombre | Nombres de 1, 2, 50 y 51 caracteres; nombre vacío. | 1 → "Mínimo 2 caracteres"; 2 y 50 válidos; 51 → "Máximo 50 caracteres"; vacío → "Introduce un nombre". | 1 → "Mínimo 2 caracteres"; 2 ("QA") válido; 51 → "Máximo 50 caracteres" (el input tiene maxlength 50); vacío → "Introduce un nombre". | OK |
| DEP-DEP-06 | P1 | Renombrar | Abrir QA Básquet → "Renombrar" → `QA Básquet 3x3` → "Guardar". Luego volver a `QA Básquet`. | El título del detalle y la grilla se actualizan en cada cambio. | Diálogo "Renombrar deporte" con el nombre precargado. "QA Básquet 3x3" y de vuelta "QA Básquet": el título del detalle se actualiza en cada cambio. | OK |
| DEP-DEP-07 | P2 | Renombrar a un nombre existente | Renombrar QA Básquet a `QA HOCKEY`. | "Ya existe un deporte con ese nombre." | "QA HOCKEY": "Ya existe un deporte con ese nombre." | OK |
| DEP-DEP-08 | P1 | Desactivar con confirmación | En QA Básquet, "Desactivar". | Confirmación: "Dejará de ofrecerse para nuevas inscripciones. Sus categorías y aranceles se conservan…" Al confirmar: aviso "Deporte desactivado", badge "Inactivo" y el botón cambia a "Activar". | Confirmación "¿Desactivar QA Básquet?" con el texto esperado (foco inicial en "Cancelar"). Al confirmar: "Deporte desactivado", badge "Inactivo" y el botón pasa a "Activar". | OK |
| DEP-DEP-09 | P1 | Los inactivos se ocultan por defecto | Volver a la lista. | QA Básquet no aparece. Con "Mostrar inactivos", aparece atenuado con el badge "Inactivo". | Por defecto la grilla muestra solo QA Hockey. Con "Mostrar inactivos" aparece QA Básquet atenuado con el badge "Inactivo". | OK |
| DEP-DEP-10 | P1 | Un deporte inactivo no se ofrece al socio | Con un socio activo (después de 07), abrir "Inscribir a un deporte". | QA Básquet no está en la lista de deportes. | Ejecutado en la fase 06: con QA Pádel desactivado, a Iván solo se le ofrece QA Tenis (QA Hockey y QA Básquet ya los tiene). QA Pádel se reactivó. | OK |
| DEP-DEP-11 | P1 | Reactivar | En QA Básquet (con "Mostrar inactivos"), "Activar". | Aviso "Deporte activado"; vuelve a la lista normal y se ofrece de nuevo a los socios. **Dejarlo activo** para el resto de las pruebas. | "Activar" → "Deporte activado", sin badge, y vuelve a la grilla normal. Queda activo. | OK |
| DEP-DEP-12 | P2 | Sin opción de borrar | Revisar la lista y el detalle. | No hay forma de borrar un deporte (solo desactivarlo). | Ni la grilla ni el detalle tienen acciones de borrar. | OK |
| DEP-DEP-13 | P2 | Deporte inexistente | Abrir `/admin/sports/00000000-0000-0000-0000-000000000000`. | Alerta "El deporte no existe o está desactivado." y el enlace "Deportes" para volver. | "El deporte no existe o está desactivado." con el enlace "Deportes". | OK |
| DEP-DEP-14 | P2 | Sin entrenador en un deporte inactivo | Desactivar QA Básquet y mirar su detalle. Reactivarlo al terminar. | No aparece "Asignar entrenador" ni en la sección Entrenadores ni en el menú de las categorías. | Con QA Pádel desactivado no aparece "Asignar entrenador" en la sección Entrenadores, y el menú de su categoría solo ofrece Editar y Desactivar. Se reactivó después. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
