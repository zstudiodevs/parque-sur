# 2. Registro de decisiones

Lo que se decidió en el proyecto, con fecha (cuando se sabe) y el motivo. Lo marcado **provisorio** está decidido
para avanzar, pero espera confirmación del club (lista completa en `PENDING.md`, "Decisiones a confirmar").

## Prioridades del club

**Encuesta de 36 funcionalidades, 27/09/2026** (define el orden del trabajo después de Members):

- **Prioritarias**: eventos del club, turnos de voluntariado, registro de ventas (al crear el evento: qué se vende,
  fecha límite de rendición, cantidad mínima o monto mínimo equivalente a pagar), partidos por categoría, citación con
  confirmación de asistencia, cronograma en el inicio, horarios de entrenamiento y suspensiones, resultados y
  estadísticas, notificaciones en la app, avisos al celular y por email (también por **WhatsApp** al teléfono del
  usuario), cartelera de novedades, comunicados del entrenador, compartir por WhatsApp, plantel de la categoría, apto
  físico y ficha médica, listas para la liga, cuota mensual, registro de pagos y estado de cuenta, caja de eventos,
  recuperar contraseña y cambio de categoría anual.
- **Más adelante**: autorizaciones de viaje para menores, reglas por deuda, descuentos familiares y becas, cuenta
  propia al cumplir 15, permisos desde la app, consentimiento de uso de imagen, carnet digital y comisión directiva.
- **Descartadas** (no construir sin que el club lo pida): datos de emergencia, asistencia a entrenamientos, **pago
  online**, reserva de instalaciones, indumentaria, documentos del club y encuestas.

**Octubre 2026, charla con la dirigencia**: lo más importante es que **los socios estén al día con la cuota**.
Prioridad máxima: aviso automático por **WhatsApp** (por encima del email para los socios; dirigentes y entrenadores
no lo necesitan tanto) al empezar el mes, con el monto a pagar en los primeros 10 días y la deuda anterior
discriminada por mes. → Se hizo Billing y el aviso de la cuota antes que el resto de la Fase 2.

**Noviembre/diciembre 2026**: tras la demo, **piloto solo para hockey** (una disciplina con pocos socios); si sale
bien, se extiende al club. → Al proponer trabajo, **priorizar lo que el piloto necesita en producción** (hosting,
backups, email real, CI, cola durable, carga de datos reales, robustez) sobre funcionalidades nuevas para otros
deportes.

## Producto y reglas del club

- **Aprobación**: lo que pide el socio queda pendiente; lo que da de alta la oficina nace aprobado.
- **Una sola afiliación viva por usuario**; titular de plan familiar ≥ 18 años (edad real); menores de 15 sin cuenta
  solo en planes familiares; solo el titular gestiona el grupo.
- **Edad deportiva** = edad al 31/12 del año; categoría mixta solo hasta 10 años.
- **Entrenador y subcomisión no son roles de Identity**: son asignaciones con historial (`From`/`To`) a socios activos.
  Los roles de Identity (`Admin`, `Secretary`) son permisos de la oficina.
- **Secretaría** (04/12/2026): toda la oficina (afiliaciones, inscripciones, cuotas y pagos, entrenadores, planes,
  deportes, panel) salvo **"Personal"** (dar roles) y **la gestión de partidos, entrenamientos y eventos**.
- **Subcomisión** (04/12/2026): gestiona partidos, entrenamientos y eventos de su deporte y ve todos sus planteles.
  **Los entrenadores no gestionan eventos**.
- **Eventos del deporte**: la respuesta es **opcional; sin respuesta cuenta como que no va**. Los invitados se
  calculan al leer (quien se inscribe después también queda invitado).
- **Avisos**: el texto lo arma en español el módulo que publica; no se avisa a quien hizo la acción; los Admin no
  reciben avisos de pedidos nuevos (el panel ya los muestra).
- **Política de privacidad obligatoria** en el registro (03/12/2026; Ley 25.326, hay datos de menores y teléfonos).
  Se guarda la fecha de aceptación. Falta que el club revise el texto y decida sobre el registro ante la AAIP.
- **Textos normalizados al guardar** (08/12/2026): nombres, calles y ciudades con una sola forma ("MARIA DEL carmen" →
  "Maria del Carmen"); las tildes que faltan no se inventan. Los datos anteriores **no se migraron**: se normalizan
  cuando el usuario guarda su perfil.
- **Dirección por partes** (08/12/2026): calle, número (o `S/N`), depto y ciudad. Las cuentas viejas tienen la
  dirección entera en `Street` y el perfil les pide completar el número.
- **Email con dominio completo** (11/12/2026, QA): `juana@parquesur` no se acepta; el dominio necesita punto y una
  extensión de 2+ letras (solo en el registro; los buscadores de cuentas siguen aceptando lo que acepta Angular).
- **Contraseña** (11/12/2026): mayúscula, minúscula, número y símbolo con letras Unicode: **la ñ y las tildes son
  letras, no símbolos**.
- **"Recordarme"** marcado por defecto en el login (11/12/2026): con la casilla, sesión en `localStorage`; sin ella,
  en `sessionStorage`.
- **Aterrizaje tras el login**: Admin → `/admin`; entrenador (no Admin) → `/coach`; el resto → `/`.

## Cuotas (Billing)

- **No hay pago online** (descartado por el club): los pagos los registra la oficina (efectivo, transferencia, otro).
- Vencimiento el **día 10** (`BillingConstants.DueDay`, constante, no configurable).
- La cuota emitida guarda una **foto del detalle**: si después cambian cuotas o inscripciones, la emitida no cambia.
- La regla de la cuota es **una sola** (`IMembershipFees` en Members.Application) para `MonthlyTotal`, la generación
  de cuotas y el ingreso estimado del panel. Si cambia, cambian los tres.
- Pagos aplicados **de la cuota más vieja a la más nueva**; **no pueden superar la deuda** (sin saldo a favor). Un
  pago no se borra: se anula con motivo.
- **Provisorio** (hasta que el club confirme): las afiliaciones **suspendidas no pagan**; quien se activa a mitad de
  mes empieza el **mes siguiente** (o la oficina genera la cuota a mano); **pagos parciales sí**; **sin recargo**; la
  deuda cuenta **desde el primer mes generado** (no hay carga de deudas anteriores).
- **Aviso de la cuota**: una sola vez por cuota (`ReminderSentAt`), también si publicar falló (nadie lo recibe dos
  veces); no avisa cuotas ya vencidas. WhatsApp primero y email de respaldo.
- **Bonificaciones** (11/12/2026, pedido de producción: socios que no pueden pagar todo; el club prioriza la cuota
  social):
  - **Plan bonificado** (p. ej. "Secretaría"): su cuota es informativa y no se cobra; **nunca es público**, solo lo
    asigna la oficina.
  - **Inscripción bonificada**: no cobra el arancel del deporte; se conserva al cambiar de categoría y al
    suspender/reactivar.
  - **Cambiar plan** de una afiliación activa o suspendida (para pasar a un socio existente a un plan bonificado).
  - En la cuota generada, lo bonificado va como **renglón en $0** con "(bonificada)"/"(bonificado)".
  - **Una cuota ya emitida no se recalcula**: se anula (si no tiene pagos) y se vuelve a generar.

## Notificaciones, email y WhatsApp

- **Canales apagados por defecto** (`Notifications:EmailEnabled`/`WhatsAppEnabled`, 30/10/2026): con un canal
  apagado no se encola nada ni se generan archivos, porque no se sabía qué almacenamiento habría. La app (campanita)
  funciona siempre. El email de recuperar la contraseña sale igual.
- **Consentimiento de WhatsApp** (lo exige Meta): arranca **sin** consentimiento; el socio lo da en "Mi perfil".
  Pendiente: decidir con el club si se pide al registrarse.
- **Meta WhatsApp Cloud API**: implementado en `feature/whatsapp-meta` pero **sin mergear** porque el club no decidió
  si paga el envío automático (las conversaciones "utility" tienen costo) y faltan los trámites de Meta (cuenta
  Business verificada, número dedicado, plantillas aprobadas). Mientras tanto, **botón "Avisar por WhatsApp"** en
  Cuotas, que abre `wa.me` con el texto armado y se manda desde el teléfono de la oficina.
- Las plantillas de Meta **no admiten saltos de línea** en los parámetros: la deuda por mes va en una sola línea.
- **Cola en memoria** para emails y WhatsApp: si la API se reinicia, lo encolado se pierde. **Aceptado para el
  piloto**; la tabla de salida (outbox) es lo siguiente si los avisos de cuota se vuelven críticos.
- **Recuperar la contraseña** con token propio (hash SHA-256, 1 h, un solo uso), no con los token providers de
  Identity (dependen de las claves de DataProtection, que en Render no persisten). Siempre responde éxito (no revela
  si la cuenta existe).

## Arquitectura

- **Monolito modular**: un host (`ParqueSur.API`), un schema y un `DbContext` por módulo, **sin FK entre schemas**:
  entre módulos solo Ids y lecturas por interfaces de Contracts, llamadas desde Application.
- **Dominio puro**: no lee el reloj; recibe `now`/`today`. **Solo `ClubClock` lee el reloj**, y "hoy" es el día en la
  zona del club (entre las 21:00 y las 00:00 de Argentina, en UTC ya es mañana).
- **Una excepción por regla**; `OperationResult<T>.Failure(exception)` deduce el status y el `code` (= nombre de la
  excepción); el frontend traduce los códigos al español. (Users mantiene el estilo viejo con mensaje y status fijo.)
- **Solo los repositorios usan `UserManager`**; las escrituras de usuarios pasan siempre por Identity.
- Refresh tokens rotados en cada uso, guardados como SHA-256; presentar uno revocado revoca todos.
- `NotificationPublisher` **nunca lanza**: la operación de origen ya se guardó en otro `DbContext`.
- **Frontend**: sin `zone.js`, signals, Signal Forms, componentes standalone sin sufijo `Component`, sin
  `@angular/animations` (CSS + `animate.enter/leave`), **gráficos sin librería** (HTML/CSS), `provideSpanishDates()`
  por componente (en la raíz suma 400 kB al bundle inicial), mobile-first.

## Base de datos e infraestructura

- **01/12/2026 — Render + Supabase**, propuesto por infraestructura de la empresa del desarrollador. Implicó dejar
  SQL Server (la edición Developer no tiene licencia de producción).
- **02/12/2026 — Solo PostgreSQL 17** (la versión de Supabase) en desarrollo, tests, `deploy/` y producción: un solo
  motor, sin duplicar migraciones. Se borraron las 14 migraciones de SQL Server y se generó una `InitialCreate` por
  contexto. Nombres en **PascalCase** (sin snake_case, menos cambios). Nombres únicos en `citext`; búsquedas con
  `ILike`. La base de desarrollo arrancó vacía (no se migraron datos de prueba).
- **API en Render plan free** (02/12/2026) con pantalla de espera en el frontend; pasar a Starter (~US$7/mes) si hace
  falta. Recomendado para el piloto: Starter + ping externo.
- **Brevo** para el email (02/12/2026): gratis (~300/día, alcanza para el aviso del día 1) y por API HTTP porque Render
  bloquea el SMTP saliente.
- **Backups en artifacts de GitHub Actions** (02/12/2026), 30 días, cifrados con `age` (datos de menores), sin otra
  cuenta. Riesgo aceptado: si se pierde el acceso al repo se pierden los backups (bajar uno al mes a un lugar del club).
- **Migrar al arrancar** en Render (`Database:MigrateOnStartup`), porque Render no tiene un paso previo al despliegue.
- **Cuentas del estudio ZStudio** para Render, Supabase y Brevo (acordado con el club, por ahora). A futuro, cuentas a
  nombre del club con 2FA y gestor de contraseñas compartido.
- Riesgos aceptados para el piloto: un aviso duplicado posible durante un despliegue (dos instancias unos segundos);
  avisos perdidos si se reinicia con la cola llena; datos en EE.UU. (mencionarlo en la política de privacidad).
- **Abiertas**: dominio del club, usuario propio de la base (hoy `postgres` del proyecto), Supabase vs. Neon (se usa
  Supabase).

## Proceso de trabajo

- **Flujo de ramas** (11/12/2026, decidido por el desarrollador con el PR #4): las ramas nuevas salen de `dev`, los PR
  van con base `dev` y después `main` se actualiza desde `dev` (paso aparte). Antes de sacar una rama, si `dev` está
  atrasado respecto de `main`, se actualiza `dev`. **Motivo**: Render despliega `main` automáticamente, así que `main`
  solo recibe lo probado en `dev`. Los PR #1 a #3 fueron directo a `main`.
- `PENDING.md` es el plan vivo (marcar `[x]` con fecha y anotar decisiones); `CLAUDE.md` es el detalle de lo hecho.
  Actualizar los dos al terminar algo.
- Commits y PR **en español**, con un título que dice qué cambia para el usuario.
- Reglas de mantenimiento (también en `CLAUDE.md`): endpoint nuevo → sumarlo a `AuthorizationTests`; variable de
  configuración nueva → también en `render.yaml`; schema nuevo → sumarlo a `deploy/backup/backup.sh`; proyecto de
  tests o paso de build nuevo → verificar que el CI lo cubra; código de error nuevo → mensaje en español en
  `utils/api-errors.ts`; límite nuevo del dominio → espejo en `utils/validation.ts`.
- Las evidencias de QA tomadas sobre datos reales no se versionan (`qa/evidencias/`).
