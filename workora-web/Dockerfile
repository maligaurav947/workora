FROM node:24.22.3-bookworm-slim AS build
WORKDIR /web
COPY package*.json ./
RUN npm ci
COPY index.html tsconfig.json vite.config.ts ./
COPY public public
COPY src src
RUN npm run build

FROM scratch
COPY --from=build /web/dist/ /
