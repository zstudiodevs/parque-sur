# Pruebas manuales (QA) — Parque Sur

Set de pruebas manuales para demostrar, **solo desde el frontend**, que la aplicación hace lo que se espera. Cada
documento cubre una funcionalidad: qué se quiere probar, los casos con sus pasos, el resultado **esperado** y una
columna **Obtenido** para completar durante la ejecución.

> Los resultados esperados salen de la especificación del sistema (reglas del club, `CLAUDE.md`, `ROADMAP.md`), no del
> código. Si la app hace otra cosa, es un hallazgo aunque "funcione".

## Cómo usarlo

1. Preparar el entorno desde cero: [00-preparacion/entorno.md](00-preparacion/entorno.md).
2. Crear los datos de prueba en el orden indicado: [00-preparacion/datos-de-prueba.md](00-preparacion/datos-de-prueba.md).
   Varios documentos dejan datos listos para los siguientes: ejecutar las carpetas **en orden (01 → 13)**.
3. En cada documento, completar la cabecera (quién, cuándo y qué commit) y, por caso, **Obtenido** y **Estado**.
4. Si un caso no da lo esperado: **no corregir nada**. Anotar lo que pasó en *Obtenido*, marcar `Falla` y describirlo en
   la sección **Hallazgos** del documento (con captura si ayuda). Ese feedback alimenta las próximas iteraciones.
5. Al terminar, volcar los totales en la [tabla resumen](#resumen-de-ejecución).

### Pasada corta (humo)

Para una verificación rápida, ejecutar solo los casos `P1` de cada documento (el flujo principal). `P2` son
validaciones y variantes importantes; `P3`, bordes y detalles de presentación.

## Convenciones

- **IDs** estables por área: `AUT` autenticación, `PER` perfil, `NAV` navegación, `DEP` deportes, `PLN` planes, `AFI`
  mi afiliación, `ADM` administración de afiliaciones, `PAN` panel, `ENT` entrenadores, `PAR` partidos, `TRN`
  entrenamientos, `NOT` notificaciones, `TRV` transversales. Si se agrega un caso, usar el siguiente número libre (no
  renumerar).
- **Estado** de cada caso:
  - `OK`: se obtuvo exactamente lo esperado.
  - `Falla`: se obtuvo otra cosa (documentar en *Hallazgos*).
  - `Bloqueado`: no se pudo ejecutar por un defecto anterior (indicar cuál).
  - `No ejecutable desde el frontend`: el resultado solo se puede ver fuera de la app (buzón de email, base de datos,
    reloj del servidor). Se dejan diseñados por si más adelante se habilita esa vía.
- **Severidad** de los hallazgos: `Crítica` (bloquea un flujo principal o expone datos), `Alta` (regla de negocio
  incumplida), `Media` (funciona con un rodeo o el mensaje es incorrecto), `Baja` (presentación, textos).
- Las personas (`qa-titular`, `qa-admin`…) y los datos (`QA Hockey`, `QA Familiar`…) están definidos en
  [datos-de-prueba.md](00-preparacion/datos-de-prueba.md).
- "Ver la notificación" significa: con la sesión de esa persona, el contador de la campana aumenta y la notificación
  aparece en `/notifications` con el título indicado.
- Fechas: **hoy** = la fecha del club (Argentina) el día de la ejecución; `hoy+7` = siete días después. Los montos se
  muestran como `$ 15.000`.

## Criterio "solo frontend"

- Todo paso y toda verificación se hace en el navegador sobre http://localhost:8080.
- **Única excepción**: asignar el rol Admin a `qa-admin` (lo hace el responsable del entorno con
  `sql/assign-roles.sql`). Es una precondición, no una prueba.
- Fuera de alcance: el contenido de los emails (mailpit), la observabilidad (Kibana, trazas, logs), `/health` y la
  base de datos. Los casos que dependen de ellos están marcados `No ejecutable desde el frontend`.
- Lo que depende del reloj se diseña para hacerlo en tiempo real cuando es razonable (por ejemplo, un partido para
  dentro de 10 minutos). Lo que no (medianoche, limpieza de notificaciones de 90 días) queda como no ejecutable.

## Índice

| Carpeta | Documentos |
|---|---|
| [00-preparacion](00-preparacion) | [entorno](00-preparacion/entorno.md) · [datos de prueba](00-preparacion/datos-de-prueba.md) |
| [01-autenticacion](01-autenticacion) | [registro](01-autenticacion/registro.md) · [login](01-autenticacion/login.md) · [sesión](01-autenticacion/sesion.md) · [recuperar contraseña](01-autenticacion/recuperar-contrasena.md) |
| [02-perfil](02-perfil) | [editar perfil](02-perfil/editar-perfil.md) · [cambiar contraseña](02-perfil/cambiar-contrasena.md) |
| [03-navegacion](03-navegacion) | [navegación responsive](03-navegacion/navegacion-responsive.md) · [tema y accesibilidad](03-navegacion/tema-y-accesibilidad.md) |
| [04-deportes](04-deportes) | [deportes](04-deportes/deportes.md) · [categorías](04-deportes/categorias.md) · [aranceles](04-deportes/aranceles.md) |
| [05-planes](05-planes) | [planes](05-planes/planes.md) · [cuotas de planes](05-planes/cuotas-de-planes.md) |
| [06-mi-afiliacion](06-mi-afiliacion) | [solicitar afiliación](06-mi-afiliacion/solicitar-afiliacion.md) · [grupo familiar](06-mi-afiliacion/grupo-familiar.md) · [inscripciones del socio](06-mi-afiliacion/inscripciones-del-socio.md) · [cuota mensual](06-mi-afiliacion/cuota-mensual.md) |
| [07-administracion-afiliaciones](07-administracion-afiliaciones) | [listado y filtros](07-administracion-afiliaciones/listado-y-filtros.md) · [aprobar y rechazar](07-administracion-afiliaciones/aprobar-y-rechazar.md) · [ciclo de vida](07-administracion-afiliaciones/ciclo-de-vida.md) · [alta en ventanilla](07-administracion-afiliaciones/alta-en-ventanilla.md) · [miembros por Admin](07-administracion-afiliaciones/miembros-por-admin.md) · [inscripciones por Admin](07-administracion-afiliaciones/inscripciones-por-admin.md) |
| [08-panel-admin](08-panel-admin) | [para revisar](08-panel-admin/para-revisar.md) · [club y composición](08-panel-admin/club-y-composicion.md) · [ingresos estimados](08-panel-admin/ingresos-estimados.md) · [deportes](08-panel-admin/deportes.md) · [evolución](08-panel-admin/evolucion.md) · [avisos](08-panel-admin/avisos.md) |
| [09-entrenadores](09-entrenadores) | [asignar entrenador](09-entrenadores/asignar-entrenador.md) · [mis categorías](09-entrenadores/mis-categorias.md) · [plantel](09-entrenadores/plantel.md) |
| [10-partidos](10-partidos) | [crear partido](10-partidos/crear-partido.md) · [citación y respuestas](10-partidos/citacion-y-respuestas.md) · [editar y suspender](10-partidos/editar-y-suspender.md) · [agenda en inicio](10-partidos/agenda-en-inicio.md) · [permisos](10-partidos/permisos.md) · [recordatorio](10-partidos/recordatorio.md) |
| [11-entrenamientos](11-entrenamientos) | [horarios](11-entrenamientos/horarios.md) · [suspensiones](11-entrenamientos/suspensiones.md) · [entrenamientos de la semana](11-entrenamientos/entrenamientos-de-la-semana.md) |
| [12-notificaciones](12-notificaciones) | [centro de notificaciones](12-notificaciones/centro-de-notificaciones.md) · [tiempo real](12-notificaciones/tiempo-real.md) · [avisos por evento](12-notificaciones/avisos-por-evento.md) |
| [13-transversales](13-transversales) | [control de acceso](13-transversales/control-de-acceso.md) · [validaciones y errores](13-transversales/validaciones-y-errores.md) · [múltiples sesiones](13-transversales/multiples-sesiones.md) |

## Cobertura de la API desde la UI

Cada endpoint de la API tiene al menos un caso que lo ejercita desde una pantalla:

| Área de la API | Casos |
|---|---|
| `Auth/register`, `login`, `refresh`, `logout`, `me` | AUT-REG-*, AUT-LOG-*, AUT-SES-* |
| `Auth/change-password`, `forgot-password`, `reset-password` | PER-PWD-*, AUT-REC-* |
| `Users/me` | PER-EDT-* |
| `Sports` (CRUD, activar, categorías, aranceles) | DEP-* |
| `Plans` (CRUD, activar, cuotas) | PLN-* |
| `Memberships/me` (solicitar, retirar, miembros, inscripciones) | AFI-* |
| `Memberships` (listado, detalle, ventanilla, aprobar, rechazar, suspender, reactivar, cancelar, miembros, inscripciones, categoría) | ADM-* |
| `Memberships/stats`, `stats/revenue`, `stats/composition`, `stats/alerts`, `stats/trends`; `Enrollments/stats`, `counts` | PAN-*, DEP-CAT-* |
| `Enrollments` (listado) | ADM-INS-* |
| `Coaches` (asignar, quitar, listado, `me`, plantel) | ENT-* |
| `Matches` (agenda, por categoría, detalle, crear, editar, citación, suspender, responder) | PAR-* |
| `Trainings` (`me`, por categoría, crear, editar, quitar, suspender, restablecer) | TRN-* |
| `Notifications` (listado, contador, leer, leer todas) y hub SignalR | NOT-* |

## Resumen de ejecución

Completar al terminar cada documento.

| Documento | Casos | OK | Falla | Bloqueado | No ejecutable | Ejecutado por / fecha |
|---|---|---|---|---|---|---|
| 01 registro | 20 | 19 | 1 | 0 | 0 | Claude / 10/10/2026 |
| 01 login | 13 | 12 | 0 | 1 | 0 | Claude / 10-11/10/2026 |
| 01 sesión | 14 | 10 | 3 | 0 | 1 | Claude / 10/10/2026 |
| 01 recuperar contraseña | 15 | 10 | 0 | 0 | 5 | Claude / 10/10/2026 |
| 02 editar perfil | 10 | 9 | 1 | 0 | 0 | Claude / 10-11/10/2026 |
| 02 cambiar contraseña | 9 | 7 | 1 | 0 | 1 | Claude / 10/10/2026 |
| 03 navegación responsive | 14 | 14 | 0 | 0 | 0 | Claude / 10-12/10/2026 |
| 03 tema y accesibilidad | 12 | 12 | 0 | 0 | 0 | Claude / 10-11/10/2026 |
| 04 deportes | 14 | 14 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 04 categorías | 16 | 16 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 04 aranceles | 12 | 12 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 05 planes | 12 | 12 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 05 cuotas de planes | 7 | 7 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 06 solicitar afiliación | 12 | 11 | 1 | 0 | 0 | Claude / 11/10/2026 |
| 06 grupo familiar | 17 | 17 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 06 inscripciones del socio | 16 | 15 | 1 | 0 | 0 | Claude / 11/10/2026 |
| 06 cuota mensual | 9 | 9 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 07 listado y filtros | 12 | 9 | 2 | 1 | 0 | Claude / 11/10/2026 |
| 07 aprobar y rechazar | 11 | 11 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 07 ciclo de vida | 12 | 12 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 07 alta en ventanilla | 8 | 8 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 07 miembros por Admin | 10 | 10 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 07 inscripciones por Admin | 13 | 11 | 1 | 1 | 0 | Claude / 11/10/2026 |
| 08 para revisar | 9 | 9 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 08 club y composición | 10 | 9 | 0 | 1 | 0 | Claude / 11/10/2026 |
| 08 ingresos estimados | 10 | 9 | 0 | 1 | 0 | Claude / 11/10/2026 |
| 08 deportes | 7 | 7 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 08 evolución | 8 | 5 | 0 | 1 | 2 | Claude / 11/10/2026 |
| 08 avisos | 9 | 7 | 0 | 2 | 0 | Claude / 11-12/10/2026 |
| 09 asignar entrenador | 14 | 14 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 09 mis categorías | 8 | 8 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 09 plantel | 13 | 13 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 10 crear partido | 13 | 13 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 10 citación y respuestas | 13 | 11 | 1 | 1 | 0 | Claude / 11-12/10/2026 |
| 10 editar y suspender | 10 | 9 | 1 | 0 | 0 | Claude / 11-12/10/2026 |
| 10 agenda en inicio | 10 | 10 | 0 | 0 | 0 | Claude / 11-12/10/2026 |
| 10 permisos | 8 | 8 | 0 | 0 | 0 | Claude / 11/10/2026 |
| 10 recordatorio | 6 | 5 | 0 | 0 | 1 | Claude / 11-12/10/2026 |
| 11 horarios | 12 | 11 | 1 | 0 | 0 | Claude / 12/10/2026 |
| 11 suspensiones | 9 | 9 | 0 | 0 | 0 | Claude / 12/10/2026 |
| 11 entrenamientos de la semana | 9 | 9 | 0 | 0 | 0 | Claude / 12/10/2026 |
| 12 centro de notificaciones | 11 | 9 | 0 | 0 | 1 | Claude / 12/10/2026 (CEN-10 opcional, no ejecutado) |
| 12 tiempo real | 9 | 7 | 1 | 0 | 0 | Claude / 12/10/2026 (RT-06 pendiente: requiere Offline en DevTools) |
| 12 avisos por evento | 19 | 18 | 0 | 0 | 1 | Claude / 12/10/2026 |
| 13 control de acceso | 10 | 10 | 0 | 0 | 0 | Claude / 12/10/2026 |
| 13 validaciones y errores | 12 | 10 | 0 | 0 | 0 | Claude / 12/10/2026 (VAL-01/02 pendientes: requieren Offline en DevTools) |
| 13 múltiples sesiones | 8 | 8 | 0 | 0 | 0 | Claude / 12/10/2026 |
| **Total** | **535** | **495** | **15** | **9** | **12** | Sin hacer: 4 (NOT-CEN-10, opcional; NOT-RT-06, TRV-VAL-01 y TRV-VAL-02 requieren Offline en DevTools) |
