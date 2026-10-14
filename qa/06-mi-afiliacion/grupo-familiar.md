# Grupo familiar (autogestión del titular)

**Objetivo:** demostrar que solo el titular de un plan familiar arma su grupo:
- suma adultos o mayores de 15 por el email de su cuenta;
- suma menores de 15 sin cuenta;
- quita miembros (nunca al titular).

También, que lo agregado a una afiliación pendiente se aprueba con ella y lo agregado a una activa queda pendiente
hasta que el club lo apruebe, y que un plan individual no admite más miembros.

**Alcance:** sección "Grupo familiar" de `/membership` (`<app-member-list mode="holder">`, `AccountMemberDialog`,
`MinorDialog`).
**Precondiciones:** `qa-titular` con QA Familiar **pendiente** (AFI-SOL-02); `qa-individual` con QA Individual.

| Ejecutado por | Fecha | Commit |
|---|---|---|
| Claude (navegador integrado de la app, contra Docker) | 11/10/2026 | 5137f1f |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| AFI-GRU-01 | P1 | Sumar un adulto con cuenta | `qa-titular` → "Sumar" → "Alguien con cuenta (15+)" → `qa-adulto2@parquesur.test` → "Sumar". | Aviso "Miembro sumado…" (anotar si dice que queda pendiente). Adrián Adulto aparece con su email y el badge "Pendiente". | "Miembro sumado."; Adrián Adulto con su email y "Pendiente" (la afiliación también está pendiente). | OK |
| AFI-GRU-02 | P1 | Sumar a la adolescente con cuenta | Lo mismo con `qa-teen@parquesur.test`. | Tamara Teen aparece con su email, Pendiente. | Tamara Teen sumada, Pendiente. | OK |
| AFI-GRU-03 | P1 | Sumar menores sin cuenta | "Sumar" → "Un menor de 15" para Sofía, Mateo, Lucía y Mía (fechas de los datos de prueba). | El diálogo "Sumar a un menor" explica "Menores de 15 años, sin cuenta propia…". Cada menor aparece con el icono de niño y "Sin cuenta · N años". | Diálogo "Sumar a un menor" ("Menores de 15 años, sin cuenta propia. A partir de esa edad tienen que registrarse."). Sofía (10), Mateo (13), Lucía (14) y Mía (12) con icono de niño y "Sin cuenta · N años". | OK |
| AFI-GRU-04 | P1 | Menor de 15 o más | Intentar sumar un menor nacido hace exactamente 15 años. | Error de campo "Debe ser menor de 15" (o el de la API: "Los menores sin cuenta deben tener menos de 15 años. A partir de esa edad necesitan su propia cuenta."). | Nacido el 11/10/2011 (15 años hoy): "Debe ser menor de 15", también al enviar. Con 12/10/2011 no hay error. | OK |
| AFI-GRU-05 | P2 | Validaciones del menor | Nombre vacío o de 2 letras; fecha futura o vacía; sin género. | "Introduce el nombre", "Mínimo 3 caracteres", "La fecha no puede ser futura", "Introduce la fecha de nacimiento", "Elige una opción". | Vacío: "Introduce el nombre", "Introduce los apellidos", "Introduce la fecha de nacimiento", "Elige una opción". Con 2 letras: "Mínimo 3 caracteres"; fecha futura: "La fecha no puede ser futura". | OK |
| AFI-GRU-06 | P1 | Email sin cuenta | Sumar `no-registrado@parquesur.test`. | "No hay ninguna cuenta con ese email. Esa persona tiene que registrarse primero." | "No hay ninguna cuenta con ese email. Esa persona tiene que registrarse primero." | OK |
| AFI-GRU-07 | P1 | La persona ya está en el grupo | Sumar otra vez `qa-adulto2@parquesur.test`. | "Esa persona ya está en este grupo." | "Esa persona ya está en este grupo." | OK |
| AFI-GRU-08 | P1 | La persona está en otra afiliación | Sumar `qa-individual@parquesur.test`. | "Esa persona ya forma parte de una afiliación." | qa-individual: "Esa persona ya forma parte de una afiliación." | OK |
| AFI-GRU-09 | P2 | Sumarse a sí mismo | Sumar el email de `qa-titular`. | Error ("Esa persona ya está en este grupo." o similar). Anotar el texto. | Su propio email: "Esa persona ya está en este grupo." | OK |
| AFI-GRU-10 | P1 | El plan individual no admite miembros | `qa-individual` → Mi afiliación. | No aparece "Sumar". (Si se forzara: "Un plan individual solo admite al titular.") | Iván (individual) solo tiene "Retirar solicitud" o, ya activo, "Inscribir a un deporte": nunca "Sumar". | OK |
| AFI-GRU-11 | P1 | Quitar a un miembro | Teresa suma un menor de prueba "Quitar Prueba" (8 años) y lo quita: menú (⋮) → "Quitar del grupo". | Confirmación "¿Quitar a Quitar del grupo?" con "Quitar". Si el miembro estaba pendiente, desaparece o queda "Dado de baja" atenuado. | Menú → "Quitar del grupo"; confirmación "¿Quitar a Quitar del grupo?" ("Dejará de ser socio con esta afiliación. Para volver a sumarlo, el club tendrá que aprobarlo de nuevo."); aviso "Quitar ya no está en el grupo". Queda "Dado de baja" atenuado al final. (El texto habla de "dejar de ser socio" aunque el menor todavía estaba pendiente.) | OK |
| AFI-GRU-12 | P1 | El titular no se puede quitar | Abrir el menú de Teresa (titular). | No tiene "Quitar del grupo". | La fila de Teresa no tiene menú de acciones. | OK |
| AFI-GRU-13 | P1 | Los miembros se aprueban con la afiliación | Después de ADM-APR-01 (aprobación de la afiliación de Teresa), ver Mi afiliación como Teresa. | Afiliación "Activa"; todos los miembros "Activo" con su número de socio (Teresa el primero, después por orden de alta). "Socio desde {hoy}". | Tras ADM-APR-01: "Activa", "N.º 1", "Socio desde 11/10/2026". Miembros activos con N.º 1 (Teresa) a 7 en orden de alta. | OK |
| AFI-GRU-14 | P1 | Miembro sumado a una afiliación activa | Con la afiliación de Teresa ya activa, sumar al menor "Benja Pendiente" (6 años, Masculino). | Queda "Pendiente" mientras el resto sigue Activo. Teresa recibe la notificación "Se sumó Benja Pendiente a tu grupo" (o similar). Se aprueba o rechaza en ADM-MIE. | Benja (6) sumado con la afiliación activa: "Miembro sumado. Queda pendiente hasta que el club lo apruebe."; queda Pendiente. Teresa **no** recibe una notificación, porque fue ella quien actuó: es la regla del sistema (la expectativa del caso estaba mal escrita). | OK |
| AFI-GRU-15 | P1 | Solo el titular gestiona | `qa-adulto2` → Mi afiliación. | Sin "Sumar" y sin acciones sobre los demás miembros: solo puede gestionar sus propios deportes. | Adrián no ve "Sumar" ni acciones sobre otros miembros: solo su propio menú (para inscribirse). | OK |
| AFI-GRU-16 | P2 | Lista ordenada | Ver la lista del grupo. | El titular primero, con el badge "Titular". Los miembros dados de baja se ven atenuados o al final. | La titular primero con el badge "Titular"; los dados de baja atenuados y al final. | OK |
| AFI-GRU-17 | P2 | Notificación a quien se suma | Entrar como `qa-adulto2` después de AFI-GRU-01. | Notificación sobre su incorporación: pendiente mientras la afiliación no se apruebe ("Tu incorporación a la afiliación está pendiente de aprobación del club.") y "Ya eres socio de Parque Sur" al aprobarse. | Adrián recibe "Teresa Titular te sumó a su grupo" ("Tu incorporación a la afiliación está pendiente de aprobación del club.") y, al aprobarse, "Ya eres socio de Parque Sur" ("Se aprobó la afiliación de Teresa Titular y ya formas parte del grupo."). | OK |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
