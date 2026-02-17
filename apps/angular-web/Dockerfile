FROM node:26.14.0-alpine AS build
# Mirrors the repository layout: package-lock.json links ../../libs/typescript/event-contracts, and npm ci rejects the
# lockfile if that path does not resolve the same way here. The folder is outside this build context, so the caller must
# pass it as the named context "event-contracts" (see docker/compose.yml).
WORKDIR /src/apps/angular-web
COPY --from=event-contracts . /src/libs/typescript/event-contracts
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npx nx build adventureworks-web --configuration=docker

FROM nginxinc/nginx-unprivileged:1.31.7-alpine AS final
COPY --from=build /src/apps/angular-web/dist/apps/adventureworks-web/browser /usr/share/nginx/html
COPY nginx.conf /etc/nginx/nginx.conf
EXPOSE 8080
