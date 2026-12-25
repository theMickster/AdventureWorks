FROM node:26.15.1-alpine AS build
# Mirrors the repository layout: package.json links ../../libs/typescript/event-contracts, and the link only resolves
# if that path exists the same way here. The folder is outside this build context, so the caller must
# pass it as the named context "event-contracts" (see docker/compose.yml).
WORKDIR /src/apps/angular-web
COPY --from=event-contracts . /src/libs/typescript/event-contracts
RUN npm install -g pnpm@12.30.1
# pnpm-workspace.yaml holds the supply-chain policy and overrides, so it must be present at install time.
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
RUN pnpm install --frozen-lockfile
COPY . .
RUN pnpm exec nx build adventureworks-web --configuration=docker

FROM nginxinc/nginx-unprivileged:1.31.7-alpine AS final
COPY --from=build /src/apps/angular-web/dist/apps/adventureworks-web/browser /usr/share/nginx/html
COPY nginx.conf /etc/nginx/nginx.conf
EXPOSE 8080
