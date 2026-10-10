# Entorno de ejecución

**Objetivo:** que todas las pruebas corran sobre un entorno limpio y reproducible, igual al de producción: imágenes
Release en Docker, base vacía y migrada desde cero.

## Levantar desde cero

Desde `deploy/` (detalle en [deploy/README.md](../../deploy/README.md)):

1. `docker compose down -v`: borra los contenedores y los volúmenes (SQL Server y Elasticsearch).
2. Revisar `deploy/.env`: contraseñas, `JWT_KEY` y que `App__FrontendUrl` apunte a http://localhost:8080.
3. `docker compose up -d --build`.
4. Esperar a que `migrator` y `db-init` terminen bien (`docker compose ps`: `exited (0)`) y a que `api` y `frontend`
   estén `running`.

| Servicio | URL | Uso en las pruebas |
|---|---|---|
| Frontend | http://localhost:8080 | **Todas las pruebas** |
| Mailpit | http://localhost:8025 | Fuera de alcance (criterio solo frontend) |
| Kibana | http://localhost:5601 | Fuera de alcance |

## Navegador y dispositivos

- Navegador principal: Chrome o Edge actualizado, **en ventanas de incógnito separadas por persona**: cada persona usa
  su propia ventana para que las sesiones no se pisen (los tokens se guardan en `localStorage`). Para tener dos
  personas a la vez sirve también un segundo perfil de navegador.
- Anchos a probar (DevTools → modo dispositivo):
  - **Móvil**: 375 × 812.
  - **Tablet**: 768 × 1024.
  - **Desktop**: 1280 × 800 o más.
- Salvo que el caso diga otra cosa, ejecutar en desktop.
- Modo oscuro: DevTools → Rendering → *Emulate CSS media feature prefers-color-scheme: dark*.
- Movimiento reducido: DevTools → Rendering → *prefers-reduced-motion: reduce*.
- Sin conexión: DevTools → Network → *Offline*. Simula que la API no responde (el frontend ya cargado sigue en
  pantalla).

## Checklist previo

| # | Verificación | Resultado |
|---|---|---|
| E-01 | http://localhost:8080 abre la pantalla "Inicia sesión" con el escudo del club y el título de pestaña "Iniciar sesión · Parque Sur" | |
| E-02 | La base está vacía: al registrar `qa-admin` no aparece el error "Ya existe una cuenta con este email." | |
| E-03 | El reloj de la máquina está en hora (los partidos y entrenamientos usan la hora local del navegador y la del club, Argentina) | |
| E-04 | Commit o etiqueta de las imágenes desplegadas, anotado aquí: ______ | |

## Datos de la ejecución

| Campo | Valor |
|---|---|
| Fecha de inicio | |
| Responsable | |
| Commit desplegado | |
| Navegador y versión | |
| Zona horaria de la máquina | |
