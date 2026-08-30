FROM node:22-alpine AS build
WORKDIR /app
COPY src/frontend/soluremant-web/package*.json ./
RUN npm ci
COPY src/frontend/soluremant-web/ ./
ARG VITE_API_BASE_URL=/api
ARG VITE_AUTH_MODE=keycloak
ARG VITE_KEYCLOAK_URL=/auth
ARG VITE_KEYCLOAK_REALM=soluremant
ARG VITE_KEYCLOAK_CLIENT_ID=soluremant-web
ENV VITE_API_BASE_URL=$VITE_API_BASE_URL
ENV VITE_AUTH_MODE=$VITE_AUTH_MODE
ENV VITE_KEYCLOAK_URL=$VITE_KEYCLOAK_URL
ENV VITE_KEYCLOAK_REALM=$VITE_KEYCLOAK_REALM
ENV VITE_KEYCLOAK_CLIENT_ID=$VITE_KEYCLOAK_CLIENT_ID
RUN npm run build

FROM nginx:1.29-alpine AS final
COPY src/frontend/soluremant-web/nginx/default.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
