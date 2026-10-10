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
| | | |

| ID | Prio | Qué se prueba | Pasos | Esperado | Obtenido | Estado |
|---|---|---|---|---|---|---|
| AFI-GRU-01 | P1 | Sumar un adulto con cuenta | `qa-titular` → "Sumar" → "Alguien con cuenta (15+)" → `qa-adulto2@parquesur.test` → "Sumar". | Aviso "Miembro sumado…" (anotar si dice que queda pendiente). Adrián Adulto aparece con su email y el badge "Pendiente". | | |
| AFI-GRU-02 | P1 | Sumar a la adolescente con cuenta | Lo mismo con `qa-teen@parquesur.test`. | Tamara Teen aparece con su email, Pendiente. | | |
| AFI-GRU-03 | P1 | Sumar menores sin cuenta | "Sumar" → "Un menor de 15" para Sofía, Mateo, Lucía y Mía (fechas de los datos de prueba). | El diálogo "Sumar a un menor" explica "Menores de 15 años, sin cuenta propia…". Cada menor aparece con el icono de niño y "Sin cuenta · N años". | | |
| AFI-GRU-04 | P1 | Menor de 15 o más | Intentar sumar un menor nacido hace exactamente 15 años. | Error de campo "Debe ser menor de 15" (o el de la API: "Los menores sin cuenta deben tener menos de 15 años. A partir de esa edad necesitan su propia cuenta."). | | |
| AFI-GRU-05 | P2 | Validaciones del menor | Nombre vacío o de 2 letras; fecha futura o vacía; sin género. | "Introduce el nombre", "Mínimo 3 caracteres", "La fecha no puede ser futura", "Introduce la fecha de nacimiento", "Elige una opción". | | |
| AFI-GRU-06 | P1 | Email sin cuenta | Sumar `no-registrado@parquesur.test`. | "No hay ninguna cuenta con ese email. Esa persona tiene que registrarse primero." | | |
| AFI-GRU-07 | P1 | La persona ya está en el grupo | Sumar otra vez `qa-adulto2@parquesur.test`. | "Esa persona ya está en este grupo." | | |
| AFI-GRU-08 | P1 | La persona está en otra afiliación | Sumar `qa-individual@parquesur.test`. | "Esa persona ya forma parte de una afiliación." | | |
| AFI-GRU-09 | P2 | Sumarse a sí mismo | Sumar el email de `qa-titular`. | Error ("Esa persona ya está en este grupo." o similar). Anotar el texto. | | |
| AFI-GRU-10 | P1 | El plan individual no admite miembros | `qa-individual` → Mi afiliación. | No aparece "Sumar". (Si se forzara: "Un plan individual solo admite al titular.") | | |
| AFI-GRU-11 | P1 | Quitar a un miembro | Teresa suma un menor de prueba "Quitar Prueba" (8 años) y lo quita: menú (⋮) → "Quitar del grupo". | Confirmación "¿Quitar a Quitar del grupo?" con "Quitar". Si el miembro estaba pendiente, desaparece o queda "Dado de baja" atenuado. | | |
| AFI-GRU-12 | P1 | El titular no se puede quitar | Abrir el menú de Teresa (titular). | No tiene "Quitar del grupo". | | |
| AFI-GRU-13 | P1 | Los miembros se aprueban con la afiliación | Después de ADM-APR-01 (aprobación de la afiliación de Teresa), ver Mi afiliación como Teresa. | Afiliación "Activa"; todos los miembros "Activo" con su número de socio (Teresa el primero, después por orden de alta). "Socio desde {hoy}". | | |
| AFI-GRU-14 | P1 | Miembro sumado a una afiliación activa | Con la afiliación de Teresa ya activa, sumar al menor "Benja Pendiente" (6 años, Masculino). | Queda "Pendiente" mientras el resto sigue Activo. Teresa recibe la notificación "Se sumó Benja Pendiente a tu grupo" (o similar). Se aprueba o rechaza en ADM-MIE. | | |
| AFI-GRU-15 | P1 | Solo el titular gestiona | `qa-adulto2` → Mi afiliación. | Sin "Sumar" y sin acciones sobre los demás miembros: solo puede gestionar sus propios deportes. | | |
| AFI-GRU-16 | P2 | Lista ordenada | Ver la lista del grupo. | El titular primero, con el badge "Titular". Los miembros dados de baja se ven atenuados o al final. | | |
| AFI-GRU-17 | P2 | Notificación a quien se suma | Entrar como `qa-adulto2` después de AFI-GRU-01. | Notificación sobre su incorporación: pendiente mientras la afiliación no se apruebe ("Tu incorporación a la afiliación está pendiente de aprobación del club.") y "Ya eres socio de Parque Sur" al aprobarse. | | |

## Hallazgos

| Caso | Severidad | Descripción | Pasos para reproducir / evidencia |
|---|---|---|---|
| | | | |
