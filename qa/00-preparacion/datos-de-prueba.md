# Datos de prueba

**Objetivo:** tener un elenco fijo de personas y datos del club que cubra todas las reglas: edades límite, géneros,
planes individual y familiar, menores sin cuenta y entrenadores. Todo se crea **desde la UI**, en el orden de
ejecución de los documentos.

## Contraseña de prueba

Todas las cuentas `qa-*` usan la misma contraseña de prueba: **`QaParque.2026`**. Cumple los cinco requisitos: 8+
caracteres, mayúscula, minúscula, número y símbolo. Es solo para este entorno local.

**Excepción:** `qa-admin` la registró el responsable del entorno con otra contraseña (la conoce el responsable).

**Cuentas de Claude** (creadas el 30/10/2026 para las pruebas en el navegador): `claude-admin@parquesur.test` (rol
Admin, asignado por SQL), `claude-titular@parquesur.test` (titular de un Grupo familiar con cuotas y pagos de prueba)
y `claude-socio@parquesur.test` (miembro de ese grupo), las tres con la contraseña `ClaudeQa.2026`. En la base de
PostgreSQL (04/12/2026) solo existen `claude-admin@parquesur.test` (Admin, asignado por SQL) y
`claude-secretaria@parquesur.test` (Secretaría, asignada desde Administración > Personal), con la misma contraseña.

## Personas

`Y` = año de la ejecución; `hoy` = fecha de la ejecución. Edades reales al día de hoy.

| Persona | Email | Nombre | Nacimiento | Género | Teléfono (AR) | Rol en las pruebas |
|---|---|---|---|---|---|---|
| Admin | `qa-admin@parquesur.test` | Ana Admin | 01/03/(Y−40) | Femenino | 11 / 23456789 | Administración. **Precondición**: el responsable le asigna el rol Admin tras registrarla. |
| Titular familiar | `qa-titular@parquesur.test` | Teresa Titular | 15/05/(Y−42) | Femenino | 11 / 34567890 | Titular de "QA Familiar"; también juega en QA Primera F |
| Adulto 2 | `qa-adulto2@parquesur.test` | Adrián Adulto | 20/07/(Y−45) | Masculino | 11 / 45678901 | Se suma al grupo familiar por email |
| Adolescente | `qa-teen@parquesur.test` | Tamara Teen | 10/02/(Y−16) | Femenino | 11 / 56789012 | 16 años con cuenta: no puede ser titular familiar; se suma al grupo; juega en QA Primera F |
| Individual | `qa-individual@parquesur.test` | Iván Individual | 12/09/(Y−30) | Masculino | 11 / 67890123 | Plan individual; juega en QA Primera M |
| Entrenadora | `qa-entrenador@parquesur.test` | Elena Entrenadora | 05/04/(Y−28) | Femenino | 11 / 78901234 | Alta en ventanilla con "QA Bonificado"; entrena QA Sub 14 F y QA Primera F |
| Rechazado | `qa-rechazado@parquesur.test` | Rodrigo Rechazado | 30/11/(Y−33) | Masculino | 11 / 89012345 | Solicitud rechazada y vuelta a pedir |
| Sin afiliación | `qa-sin-afiliacion@parquesur.test` | Sergio Sinafiliacion | 08/08/(Y−25) | Masculino | 11 / 90123456 | Usuario con sesión pero sin afiliación (control de acceso) |
| Descartable | `qa-recupero@parquesur.test` | Rita Recupero | 01/01/(Y−35) | Femenino | 11 / 11112222 | Recuperar y cambiar la contraseña; afiliación descartable para cancelar (ADM-CIC) |
| Descartable | `qa-extra@parquesur.test` | Ezequiel Extra | 02/02/(Y−38) | Masculino | 11 / 22223333 | El Admin lo suma y lo quita de un grupo (ADM-MIE) |
| Descartable | `qa-plan@parquesur.test` | Paula Plan | 03/03/(Y−29) | Femenino | 11 / 33334444 | Aprobación con cambio de plan (ADM-APR-03) |
| Descartable | `qa-teen2@parquesur.test` | Tina Teen Dos | 05/05/(Y−16) | Femenino | 11 / 44445555 | Alta en ventanilla de un plan familiar con 16 años (ADM-VEN-07) |

Dirección para todos: `Calle QA 123`; ciudad: `La Plata`.

### Menores sin cuenta (los carga `qa-titular` en su grupo)

| Menor | Nacimiento | Género | Edad deportiva (al 31/12/Y) | Para qué |
|---|---|---|---|---|
| Sofía Menor | 01/06/(Y−10) | Femenino | 10 | Categoría mixta QA Mini; el año que viene tendrá 11 → aviso de "Categorías para Y+1" |
| Mateo Menor | 01/03/(Y−13) | Masculino | 13 | QA Sub 14 M |
| Lucía Menor | **hoy + 45 días − 15 años** | Femenino | 15 (si la ejecución es antes del 17/11; si no, 14) | Edad real 14 y cumple 15 dentro de 90 días → aviso "Cumple 15 el …". Con edad deportiva 15 juega QA Primera F (menor sin cuenta en un plantel de mayores) |
| Mía Menor | 01/04/(Y−12) | Femenino | 12 | QA Sub 14 F |

## Datos del club (los crea `qa-admin`)

| Dato | Detalle | Creado en |
|---|---|---|
| Deporte **QA Hockey** | Arancel $ 15.000 desde hoy; programado $ 18.000 desde hoy+30 | DEP-DEP, DEP-ARA |
| Categorías de QA Hockey | **QA Mini** (Mixta, sin mínima, máx. 10) · **QA Sub 14 F** (Femenina, 11–14) · **QA Sub 14 M** (Masculina, 11–14) · **QA Primera F** (Femenina, 15–sin máx.) · **QA Primera M** (Masculina, 15–sin máx.) | DEP-CAT |
| Deporte **QA Básquet** | Arancel $ 10.000 desde hoy; categoría **QA Libre M** (Masculina, 15–sin máx.) | DEP-DEP |
| Plan **QA Individual** | Individual, público, cuota $ 20.000 desde hoy | PLN |
| Plan **QA Familiar** | Grupo familiar, público, cuota $ 35.000 desde hoy | PLN |
| Plan **QA Bonificado** | Individual, **no público**, cuota $ 0 desde hoy | PLN |

## Orden de creación

1. **01-autenticacion/registro**: registrar todas las personas (la UI inicia sesión sola tras cada registro: cerrar
   sesión antes de la siguiente).
2. **Precondición manual**: el responsable asigna Admin a `qa-admin` con `sql/assign-roles.sql`. `qa-admin` cierra
   sesión y vuelve a entrar (el rol llega con el login).
3. **04-deportes** y **05-planes**: el catálogo del club.
4. **06-mi-afiliacion**:
   - `qa-titular` pide QA Familiar y suma a los menores, a `qa-adulto2` y a `qa-teen`.
   - `qa-individual` pide QA Individual.
   - `qa-rechazado` pide QA Individual.
5. **07-administracion-afiliaciones**:
   - `qa-admin` aprueba y rechaza.
   - Alta en ventanilla de `qa-entrenador` con QA Bonificado.
   - Inscripciones de las personas y los menores aprobadas.
6. **09-entrenadores**: `qa-entrenador` asignada a QA Sub 14 F (Principal) y QA Primera F (Ayudante).
7. **10-partidos** y **11-entrenamientos**: la entrenadora crea partidos y horarios.

## Estado esperado al terminar la preparación (referencia para 08-panel-admin)

| Afiliación | Plan | Estado | Miembros activos | Inscripciones activas |
|---|---|---|---|---|
| Teresa Titular | QA Familiar | Activa | Teresa, Adrián, Tamara, Sofía, Mateo, Lucía, Mía (7) | Sofía → QA Mini; Mateo → QA Sub 14 M; Mía → QA Sub 14 F; Lucía, Tamara y Teresa → QA Primera F |
| Iván Individual | QA Individual | Activa | Iván (1) | Iván → QA Primera M y QA Básquet / QA Libre M |
| Elena Entrenadora | QA Bonificado | Activa | Elena (1) | — |
| Rodrigo Rechazado | QA Individual | Rechazada → nueva Pendiente | — | — |

Este estado puede variar si los documentos de ciclo de vida (suspender, cancelar) se ejecutan sobre estas mismas
afiliaciones. Esos documentos indican cuándo **restaurar** el estado o usar una afiliación descartable.
