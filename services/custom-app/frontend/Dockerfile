# Build stage
FROM node:22-slim AS build
WORKDIR /app

COPY package.json ./
RUN npm install --legacy-peer-deps && npm install --no-save @rolldown/binding-linux-x64-gnu @rollup/rollup-linux-x64-gnu

COPY index.html tsconfig*.json vite.config.* *.d.ts ./
COPY src ./src
COPY public ./public

RUN npm run build

# Production stage met Nginx
FROM nginx:1.27.1-alpine
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]