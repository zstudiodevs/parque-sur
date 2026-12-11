// Se ejecuta antes de los tests de cada archivo. El builder de Angular corre Vitest sin aislar los
// archivos (`isolate: false`): varios specs comparten el mismo `localStorage` y una sesión que deja
// uno (p. ej. un token de Admin) la levanta el `AuthStore` del siguiente. Cada test empieza limpio
// (también `sessionStorage`, donde queda la sesión sin "Recordarme").
beforeEach(() => {
  localStorage.clear();
  sessionStorage.clear();
});
