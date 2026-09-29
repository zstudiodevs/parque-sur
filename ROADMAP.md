# Roadmap

Próximos pasos, según las prioridades que marcó el club (encuesta de funcionalidades, 27/09/2026). La fase 1 (base de
comunicación) empezó con las notificaciones en la app, ya implementadas.

## 1. Plantel de la categoría — hecho (28/09/2026)

`GET /api/Coaches/me/categories/{id}/players` (solo para quien entrena hoy la categoría) y la pantalla
`/coach/categories/:id`, enlazada desde "Mis categorías": jugadores activos y pendientes con edad deportiva, número de
socio y contacto (teléfono, WhatsApp y email), más el del titular para los menores de 18. Se reutiliza para las
citaciones de la fase 2.

- Pendiente: revisarlo en el navegador con un entrenador real (hace falta un Admin para asignarlo).

## 2. Agenda: entrenamientos y partidos con citación (fase 2)

Es lo que el club pidió primero, y las notificaciones ya están listas para avisar. Módulo nuevo `Schedule`:

- Horarios fijos de entrenamiento por categoría y aviso de suspensión.
- Partidos con día, hora, rival, lugar e indicaciones.
- Citación de jugadores desde el plantel y confirmación "voy / no voy" (el titular confirma por los menores).
- Cronograma en `Home` (hoy es un placeholder) con lo próximo del socio y de su grupo familiar.

Conviene hacerlo en dos entregas: primero partidos con citación y cronograma, después los entrenamientos.

- **Primera entrega — hecha (29/09/2026)**: módulo `Schedule` con partidos, citación desde el plantel, "va / no va"
  (el titular contesta por su grupo), avisos (citación, cambios, suspensión) y "Próximos partidos" en `Home`. Tests del
  backend (1070) y del frontend (239) en verde.
- Pendiente de esta entrega: revisarla en el navegador (hace falta un Admin para asignar un entrenador).
- Segunda entrega: entrenamientos (horarios fijos y suspensiones) y recordatorio del día anterior.

## 3. Envío de emails y recuperar la contraseña

Lo que falta de la fase 1. Hay que elegir proveedor (SMTP del club, o un servicio como SendGrid o Resend) y conseguir
sus credenciales: depende del club. Con eso resuelto, el resto es rápido:

- Recuperar la contraseña.
- Que las notificaciones importantes lleguen también por email, reusando el texto que ya arma el backend.

## Pendientes chicos

- El panel de administración no se revisó en el navegador con un Admin real (hace falta la contraseña de
  `sports-admin@`, o asignar el rol Admin a una cuenta de prueba con `sql/assign-roles.sql`).
- Las notificaciones viejas nunca se borran: falta una limpieza periódica.
