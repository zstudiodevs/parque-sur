# Editar el perfil

**Objetivo:** demostrar que cada usuario puede corregir sus datos personales con las mismas validaciones del registro,
que el email no se puede cambiar, que los cambios se guardan y se ven en toda la app (saludo, avatar, menú) y que solo
se puede guardar cuando hay cambios.

**Alcance:** sección "Datos personales" de `/profile`.
**Precondiciones:** `qa-individual` con sesión.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| PER-EDT-01 | P1 | El perfil muestra los datos del registro | Abrir Mi perfil (navegación o menú del avatar). | El título de la pestaña es "Mi perfil · Parque Sur". Se ven "Email de acceso: qa-individual@parquesur.test" (sin poder editarlo) y los datos del registro en cada campo; el teléfono, separado en país +54, área 11 y número. | | |
| PER-EDT-02 | P1 | "Guardar cambios" solo con cambios | Abrir la pantalla sin tocar nada. Cambiar la ciudad. Volver a dejar el valor original. | Sin cambios, "Guardar cambios" está deshabilitado y no se ve "Descartar". Al cambiar algo, los dos se habilitan. | | |
| PER-EDT-03 | P1 | Guardar cambios | Cambiar el nombre a "Ivo" y la ciudad a "Rosario", "Guardar cambios". | "Guardando…" y luego el aviso "Datos guardados". El saludo de Inicio dice "Hola, Ivo"; las iniciales del avatar y el menú de usuario se actualizan sin recargar. Tras recargar, los datos persisten. "Guardar cambios" vuelve a quedar deshabilitado. | | |
| PER-EDT-04 | P2 | Descartar | Cambiar varios campos y tocar "Descartar". | Vuelven los valores guardados y desaparecen los errores y el estado modificado. | | |
| PER-EDT-05 | P2 | Validaciones iguales a las del registro | Vaciar el nombre; poner apellidos de 2 letras; dirección de 4; ciudad de 51; fecha futura; área `011`. | Mensajes: "Introduce tu nombre", "Mínimo 3 caracteres", "Mínimo 5 caracteres", "Máximo 50 caracteres", "La fecha no puede ser futura", "Sin el 0". No se envía. | | |
| PER-EDT-06 | P2 | Cambiar el teléfono de país | Cambiar a Uruguay (+598), número `94123456`, guardar y recargar. | Se guarda y al recargar se muestra con Uruguay seleccionado y el número separado. | | |
| PER-EDT-07 | P2 | Cambiar la fecha de nacimiento afecta la edad | Cambiar la fecha de nacimiento de `qa-individual` a un año antes y guardar. Ver luego, como Admin, el detalle de su afiliación (07). | La edad del titular en el detalle de la afiliación refleja el cambio. Volver a dejar la fecha original. | | |
| PER-EDT-08 | P2 | Cambiar el género afecta las categorías | Cambiar el género de `qa-individual` a Femenino, guardar y abrir "Inscribir a un deporte" en Mi afiliación (cuando ya sea socio). Volver a Masculino al terminar. | En el diálogo, el encabezado dice "· Femenino ·" y las categorías masculinas aparecen deshabilitadas con el motivo. | | |
| PER-EDT-09 | P3 | Error de la API al guardar | Activar Offline y guardar un cambio. | Alerta en la tarjeta: "No se puede conectar con el servidor. Revisa tu conexión." Los datos escritos no se pierden. | | |
| PER-EDT-10 | P3 | No se puede cambiar el email | Buscar cualquier forma de editar el email en la pantalla. | No existe. El email solo se muestra. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
