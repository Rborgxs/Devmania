# Front com SSR.  docker build -t devmania-front frontend

FROM node:22-bookworm-slim AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund

COPY . .
RUN npx ng build --configuration production

FROM node:22-alpine AS runtime
WORKDIR /app

ENV NODE_ENV=production \
    PORT=4000

# O build do Angular já empacota as dependências do servidor (express) no server.mjs.
COPY --from=build --chown=node:node /app/dist/devmania ./dist/devmania
USER node

EXPOSE 4000
CMD ["node", "dist/devmania/server/server.mjs"]
