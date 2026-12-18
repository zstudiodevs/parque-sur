# 5. Memoria de Claude (cuenta personal) — volcado completo

Al 12/12/2026 la memoria persistente de Claude Code para este proyecto tenía **cuatro entradas**. Están acá completas
y al día. Todo lo que dicen ya quedó también en `CLAUDE.md` y en los otros documentos del handoff, así que recrearlas
es opcional: sirven para que la cuenta nueva las tenga presentes aunque no lea el handoff.

## Cómo recrearlas en la cuenta del estudio

La memoria vive en `~/.claude/projects/<carpeta-del-proyecto>/memory/`, un archivo por entrada más un índice
`MEMORY.md`. Lo más simple es pedirle a Claude, ya desde la cuenta del estudio:

> Leé `docs/handoff/05-memoria-de-claude.md` y guardá cada entrada en tu memoria del proyecto, una por archivo.

## Entrada 1 — Prioridades del club (tipo: proyecto)

El club respondió la encuesta de 36 funcionalidades el **27/09/2026**:

- **Prioritarias**: eventos del club, turnos de voluntariado, registro de ventas (al crear el evento: qué se vende,
  fecha límite de rendición, cantidad mínima o monto mínimo equivalente a pagar), partidos por categoría, citación con
  confirmación de asistencia, cronograma en el inicio, horarios de entrenamiento y suspensiones, resultados y
  estadísticas, notificaciones en la app, avisos al celular y por email (también por WhatsApp al teléfono del
  usuario), cartelera de novedades, comunicados del entrenador, compartir por WhatsApp, plantel de la categoría, apto
  físico y ficha médica, listas para la liga, cuota mensual, registro de pagos y estado de cuenta, caja de eventos,
  recuperar contraseña y cambio de categoría anual.
- **Más adelante**: autorizaciones de viaje para menores, reglas por deuda, descuentos familiares y becas, cuenta
  propia al cumplir 15, permisos desde la app, consentimiento de uso de imagen, carnet digital y comisión directiva.
- **Descartadas**: datos de emergencia, asistencia a entrenamientos, pago online, reserva de instalaciones,
  indumentaria, documentos del club y encuestas.
- **Octubre 2026** (charla con la dirigencia): lo más importante es que los socios estén al día con la cuota.
  Prioridad máxima: aviso automático por WhatsApp (por encima del email para socios; no tanto para dirigentes y
  entrenadores) al empezar el mes, con el monto a pagar en los primeros 10 días y la deuda anterior discriminada por
  mes. Requería Billing (ya hecho, igual que el aviso; falta el envío automático por Meta).

**Por qué**: define el roadmap. **Cómo aplicarlo**: proponer y ordenar el trabajo nuevo según esta lista; no
construir lo descartado sin que se pida.

## Entrada 2 — Piloto de hockey (tipo: proyecto)

La demo del MVP con gente del club fue satisfactoria (contado el 18/11/2026). Se acordó hablar con el presidente para
un **despliegue mínimo solo para hockey**; si sale bien, se extiende al resto del club. El **01/12/2026** el club quiso
avanzar (una disciplina con pocos socios); infraestructura de la empresa del desarrollador propuso Render + Supabase
(implicó migrar a PostgreSQL); el plan por fases está en `ROADMAP-DESPLIEGUE.md`. Desde el 03/12/2026 está desplegado
y con socios reales.

**Por qué**: el foco pasó de "preparar la demo" a "producción de un piloto acotado". **Cómo aplicarlo**: priorizar lo
que el piloto necesita en producción (hosting, backups, email real, CI, cola durable, carga de datos reales) sobre
funcionalidades nuevas para otros deportes.

## Entrada 3 — Despliegue en Render (tipo: referencia)

Desplegado el **03/12/2026** con el Blueprint `render.yaml`. Por acuerdo con el club, Render, Supabase y Brevo están
**por ahora en las cuentas del estudio ZStudio**, no del club.

- API: https://parquesur-api.onrender.com (plan free, `/health`). Frontend: https://parquesur-app.onrender.com.
- Base: proyecto Supabase "ParqueSurDemo", *session pooler* `aws-2-us-east-1.pooler.supabase.com:5432`. La contraseña
  la tiene el desarrollador: **nunca guardarla** en el repo ni en la memoria.
- Email por Brevo (hubo problemas con la verificación por SMS de Brevo antes de lograrlo).
- La comisión del club lo probó y se publicó el aviso en el grupo de socios (03/12/2026): **hay socios reales
  usándolo**.
- Contraseña de la base cambiada y backups activos en GitHub (secreto + variable, corrida manual hecha) el 03/12/2026;
  el par de claves `age` se regeneró el 08/12/2026 y la restauración se probó el 09/12/2026. La clave privada la
  guarda el desarrollador (nunca en el repo ni en GitHub).

## Entrada 4 — Flujo de ramas (tipo: indicación del desarrollador)

Las ramas nuevas siempre salen de `dev`. Si todo está bien, se fusionan en `dev` (PR con base `dev`) y después `main`
se actualiza desde `dev`. Antes de sacar una rama, si `dev` está atrasado respecto de `main`, se actualiza `dev`
primero. Decidido el **11/12/2026**, con el PR #4 de bonificaciones.

**Por qué**: Render despliega desde `main` (`autoDeployTrigger: checksPass`), así que `main` solo recibe lo probado en
`dev`. Antes, los PR #1 a #3 iban directo a `main`.

**Cómo aplicarlo**: `git fetch` y comparar `origin/dev` con `origin/main` antes de crear una rama; abrir los PR con
`--base dev`; llevar `dev` a `main` es un paso aparte, después de fusionar en `dev`.

## Lo que Claude sabía sin tenerlo anotado

- El desarrollador escribe en **español** (Argentina) y espera respuestas, documentación, commits y PR en español.
- Las preguntas al club se acumulan en `PENDING.md` ("(club)" y "Decisiones a confirmar"): el desarrollador las lleva a
  la dirigencia y vuelve con las respuestas; al recibirlas, anotarlas ahí con la fecha.
- Las cuentas de prueba creadas por Claude para recorrer la app en el navegador se llaman `claude-*@parquesur.test`
  (ver `qa/00-preparacion/datos-de-prueba.md`).
