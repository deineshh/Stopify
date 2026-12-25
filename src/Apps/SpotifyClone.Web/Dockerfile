FROM node:24-alpine AS dependencies

WORKDIR /app

COPY package*.json ./
RUN npm ci

# Docker Compose bind-mounts the source over /app and keeps node_modules in a volume.
FROM dependencies AS dev

COPY . .

EXPOSE 4200

# The dev proxy (/api, /hubs, /audio, /images -> proxy.conf.mjs) is configured in angular.json.
# --poll: file events from a Windows or macOS host don't reach the container through the bind
# mount, so without polling ng serve never sees an edit until the container restarts.
CMD ["npx", "ng", "serve", "--host", "0.0.0.0", "--poll", "2000"]

FROM dependencies AS build

COPY . .
RUN npx ng build

# Only the finished build. The server is bundled, so it doesn't need node_modules.
FROM node:24-alpine AS prod

WORKDIR /app
ENV NODE_ENV=production

COPY --from=build /app/dist/SpotifyClone.Web ./

USER node
EXPOSE 4000

CMD ["node", "server/server.mjs"]
