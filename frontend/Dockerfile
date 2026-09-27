# Build de producción de Angular servido por nginx (sin root), que además hace de proxy de /api hacia la API.

FROM node:24-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN --mount=type=cache,target=/root/.npm npm ci
COPY . .
RUN npm run build

FROM nginxinc/nginx-unprivileged:1.29-alpine AS web
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/parque-sur/browser /usr/share/nginx/html
EXPOSE 8080
