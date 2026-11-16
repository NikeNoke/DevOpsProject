FROM nginx:1.27.1-alpine

# Verwijder standaard Nginx pagina
RUN rm -rf /usr/share/nginx/html/*

# Kopieer statische HTML/CSS bestanden
COPY ./src /usr/share/nginx/html

EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
