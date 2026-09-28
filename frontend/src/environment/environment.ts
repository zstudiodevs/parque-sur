export const environment = {
  production: true,
  // Mismo origen: el servidor web (nginx en Docker) reenvía /api a la API, así que no hace falta CORS
  apiUrl: '/api',
  // Notificaciones en tiempo real (SignalR); nginx lo reenvía como WebSocket
  hubUrl: '/api/hubs/notifications',
};
