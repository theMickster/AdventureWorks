FROM node:24.22.3-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npx nx build adventureworks-web --configuration=docker

FROM nginxinc/nginx-unprivileged:1.31.7-alpine AS final
COPY --from=build /app/dist/apps/adventureworks-web/browser /usr/share/nginx/html
COPY nginx.conf /etc/nginx/nginx.conf
EXPOSE 8080
