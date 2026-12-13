FROM node:22-alpine AS build

WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci --ignore-scripts

COPY . .
ARG VITE_BACKEND_API_URL
ENV VITE_APP_ENV=production \
    VITE_BACKEND_API_URL=${VITE_BACKEND_API_URL} \
    NODE_OPTIONS=--max-old-space-size=768
# CI verifies TypeScript before deployment. The VPS only bundles the static UI.
RUN npm run build:ui

# The local exporter copies the static site without leaving a Node runtime image
# or a second long-running container on the VPS.
FROM scratch
COPY --from=build /src/ui/dist/ /
