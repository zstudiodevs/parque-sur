export const environment = {
  production: true,
  // Mismo origen: el servidor web (nginx en Docker) reenvía /api a la API, así que no hace falta CORS
  apiUrl: '/api',
};
