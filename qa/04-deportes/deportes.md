# Deportes (administración)

**Objetivo:** demostrar que el Admin puede crear, renombrar, desactivar y reactivar deportes, que los nombres no se
repiten (sin distinguir mayúsculas), que un deporte nunca se borra y que los inactivos solo los ve el Admin: no se
ofrecen para inscribirse.

**Alcance:** `/admin/sports` y la cabecera de `/admin/sports/:id`.
**Precondiciones:** `qa-admin` con el rol, base sin deportes.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| DEP-DEP-01 | P2 | Estado vacío | Abrir Deportes sin ninguno cargado. | "Todavía no hay deportes activos. Crea el primero para cargar sus categorías y aranceles." | | |
| DEP-DEP-02 | P1 | Crear un deporte | "Nuevo deporte", nombre `QA Hockey`, "Crear". | Se cierra el diálogo y QA Hockey aparece en la grilla con "Categorías: 0" (o equivalente) y "Arancel: Sin arancel". | | |
| DEP-DEP-03 | P1 | Crear el segundo deporte | Crear `QA Básquet`. | Aparecen los dos deportes. | | |
| DEP-DEP-04 | P1 | Nombre repetido | Crear `qa hockey`. | Error en el diálogo: "Ya existe un deporte con ese nombre." El diálogo queda abierto. | | |
| DEP-DEP-05 | P2 | Límites del nombre | Nombres de 1, 2, 50 y 51 caracteres; nombre vacío. | 1 → "Mínimo 2 caracteres"; 2 y 50 válidos; 51 → "Máximo 50 caracteres"; vacío → "Introduce un nombre". | | |
| DEP-DEP-06 | P1 | Renombrar | Abrir QA Básquet → "Renombrar" → `QA Básquet 3x3` → "Guardar". Luego volver a `QA Básquet`. | El título del detalle y la grilla se actualizan en cada cambio. | | |
| DEP-DEP-07 | P2 | Renombrar a un nombre existente | Renombrar QA Básquet a `QA HOCKEY`. | "Ya existe un deporte con ese nombre." | | |
| DEP-DEP-08 | P1 | Desactivar con confirmación | En QA Básquet, "Desactivar". | Confirmación: "Dejará de ofrecerse para nuevas inscripciones. Sus categorías y aranceles se conservan…" Al confirmar: aviso "Deporte desactivado", badge "Inactivo" y el botón cambia a "Activar". | | |
| DEP-DEP-09 | P1 | Los inactivos se ocultan por defecto | Volver a la lista. | QA Básquet no aparece. Con "Mostrar inactivos", aparece atenuado con el badge "Inactivo". | | |
| DEP-DEP-10 | P1 | Un deporte inactivo no se ofrece al socio | Con un socio activo (después de 07), abrir "Inscribir a un deporte". | QA Básquet no está en la lista de deportes. | | |
| DEP-DEP-11 | P1 | Reactivar | En QA Básquet (con "Mostrar inactivos"), "Activar". | Aviso "Deporte activado"; vuelve a la lista normal y se ofrece de nuevo a los socios. **Dejarlo activo** para el resto de las pruebas. | | |
| DEP-DEP-12 | P2 | Sin opción de borrar | Revisar la lista y el detalle. | No hay forma de borrar un deporte (solo desactivarlo). | | |
| DEP-DEP-13 | P2 | Deporte inexistente | Abrir `/admin/sports/00000000-0000-0000-0000-000000000000`. | Alerta "El deporte no existe o está desactivado." y el enlace "Deportes" para volver. | | |
| DEP-DEP-14 | P2 | Sin entrenador en un deporte inactivo | Desactivar QA Básquet y mirar su detalle. Reactivarlo al terminar. | No aparece "Asignar entrenador" ni en la sección Entrenadores ni en el menú de las categorías. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
