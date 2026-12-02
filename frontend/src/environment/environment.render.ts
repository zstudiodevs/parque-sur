export const environment = {
  production: true,
  // Static Site de Render: la API está en otro dominio (CORS), así que las URLs son absolutas.
  // Es la URL que da Render al servicio `parquesur-api`; cambiarla por api.<dominio> cuando el club tenga dominio.
  apiUrl: 'https://parquesur-api.onrender.com/api',
  hubUrl: 'https://parquesur-api.onrender.com/api/hubs/notifications',
};
