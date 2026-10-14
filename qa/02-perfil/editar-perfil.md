# Editar el perfil

**Objetivo:** demostrar que cada usuario puede corregir sus datos personales con las mismas validaciones del registro,
que el email no se puede cambiar, que los cambios se guardan y se ven en toda la app (saludo, avatar, menú) y que solo
se puede guardar cuando hay cambios.

**Alcance:** sección "Datos personales" de `/profile`.
**Precondiciones:** `qa-individual` con sesión.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 10/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PER-EDT-01 | P1 | El perfil muestra los datos del registro | Abrir Mi perfil (navegación o menú del avatar). | El título de la pestaña es "Mi perfil · Parque Sur". Se ven "Email de acceso: qa-individual@parquesur.test" (sin poder editarlo) y los datos del registro en cada campo; el teléfono, separado en país +54, área 11 y número. | Pestaña "Mi perfil · Parque Sur". "Email de acceso: qa-individual@parquesur.test" como texto (no hay input de email). Datos del registro cargados; teléfono +54 / 11 / 67890123; género Masculino; 12/09/1996. | OK |
| PER-EDT-02 | P1 | "Guardar cambios" solo con cambios | Abrir la pantalla sin tocar nada. Cambiar la ciudad. Volver a dejar el valor original. | Sin cambios, "Guardar cambios" está deshabilitado y no se ve "Descartar". Al cambiar algo, los dos se habilitan. | Sin cambios: solo "Guardar cambios" deshabilitado. Al cambiar la ciudad aparecen "Descartar" y "Guardar cambios" habilitados. **Al volver a escribir el valor original siguen habilitados** (el formulario queda "modificado" aunque no haya diferencias con lo guardado). | Falla |
| PER-EDT-03 | P1 | Guardar cambios | Cambiar el nombre a "Ivo" y la ciudad a "Rosario", "Guardar cambios". | "Guardando…" y luego el aviso "Datos guardados". El saludo de Inicio dice "Hola, Ivo"; las iniciales del avatar y el menú de usuario se actualizan sin recargar. Tras recargar, los datos persisten. "Guardar cambios" vuelve a quedar deshabilitado. | Nombre "Ivo" y ciudad "Rosario" → aviso "Datos guardados"; Inicio dice "Hola, Ivo" y el usuario de la barra lateral "Ivo Individual" sin recargar (las iniciales siguen "II", que es lo correcto). Tras recargar, persisten. "Guardar cambios" vuelve a deshabilitarse. | OK |
| PER-EDT-04 | P2 | Descartar | Cambiar varios campos y tocar "Descartar". | Vuelven los valores guardados y desaparecen los errores y el estado modificado. | Tras cambiar nombre, apellidos (con error "Mínimo 3 caracteres") y dirección, "Descartar" restaura los valores guardados, borra los errores y oculta el botón. | OK |
| PER-EDT-05 | P2 | Validaciones iguales a las del registro | Vaciar el nombre; poner apellidos de 2 letras; dirección de 4; ciudad de 51; fecha futura; área `011`. | Mensajes: "Introduce tu nombre", "Mínimo 3 caracteres", "Mínimo 5 caracteres", "Máximo 50 caracteres", "La fecha no puede ser futura", "Sin el 0". No se envía. | "Introduce tu nombre", "Mínimo 3 caracteres", "Mínimo 5 caracteres", "Máximo 50 caracteres", "La fecha no puede ser futura", "Sin el 0". Al enviar no sale ninguna petición. Observación: con la fecha `31/02/2000` el perfil muestra "Introduce tu fecha de nacimiento" en lugar de "Fecha no válida…" (mismo origen que AUT-REG-14). | OK |
| PER-EDT-06 | P2 | Cambiar el teléfono de país | Cambiar a Uruguay (+598), número `94123456`, guardar y recargar. | Se guarda y al recargar se muestra con Uruguay seleccionado y el número separado. | Uruguay (+598), sin área, 94123456 → "Datos guardados". Al recargar: +598, área vacía, 94123456. (Después se restauraron los datos del elenco.) | OK |
| PER-EDT-07 | P2 | Cambiar la fecha de nacimiento afecta la edad | Cambiar la fecha de nacimiento de `qa-individual` a un año antes y guardar. Ver luego, como Admin, el detalle de su afiliación (07). | La edad del titular en el detalle de la afiliación refleja el cambio. Volver a dejar la fecha original. | Ejecutado en la fase 07: con la fecha de Iván un año antes, el detalle del Admin pasa de "30 años" a "31 años". Se restauró. | OK |
| PER-EDT-08 | P2 | Cambiar el género afecta las categorías | Cambiar el género de `qa-individual` a Femenino, guardar y abrir "Inscribir a un deporte" en Mi afiliación (cuando ya sea socio). Volver a Masculino al terminar. | En el diálogo, el encabezado dice "· Femenino ·" y las categorías masculinas aparecen deshabilitadas con el motivo. | Ejecutado en la fase 06: Iván con género Femenino → el diálogo dice "Iván Individual · Femenino · 30 años al 31/12" y QA Pádel M aparece deshabilitada con "Solo masculina". Se restauró Masculino. | OK |
| PER-EDT-09 | P3 | Error de la API al guardar | Activar Offline y guardar un cambio. | Alerta en la tarjeta: "No se puede conectar con el servidor. Revisa tu conexión." Los datos escritos no se pierden. | Simulando la caída de la red (la app usa fetch): alerta en la tarjeta "No se puede conectar con el servidor. Revisa tu conexión." y el valor escrito se conserva. | OK |
| PER-EDT-10 | P3 | No se puede cambiar el email | Buscar cualquier forma de editar el email en la pantalla. | No existe. El email solo se muestra. | El email solo se muestra; no hay ningún campo ni acción para editarlo. | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| PER-EDT-02 | Baja | "Guardar cambios" y "Descartar" siguen habilitados después de volver a escribir el valor original: el formulario usa `dirty()` (si se tocó), no si difiere de lo guardado. | Mi perfil → cambiar la ciudad a "Rosario" → volver a escribir "La Plata": los dos botones siguen activos. |
| PER-EDT-05 | Baja | En Mi perfil, escribir una fecha inexistente (`31/02/2000`) muestra "Introduce tu fecha de nacimiento" en lugar de "Fecha no válida. Usa el formato dd/mm/aaaa". Mismo origen que AUT-REG-14. | Mi perfil → Fecha de nacimiento: borrar y escribir `31/02/2000`. |
