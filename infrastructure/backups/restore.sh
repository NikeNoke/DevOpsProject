#!/bin/bash
# Gebruik: bash infrastructure/backups/restore.sh backups/backup_X.tar.gz.enc
set -euo pipefail
export MSYS_NO_PATHCONV=1
FILE=$(realpath "$1")
cd "$(dirname "$0")/../.."

PASS=$(grep '^BACKUP_PASSWORD=' .env | cut -d= -f2- | tr -d '\r')
export PASS
TMP=$(mktemp -d)
STOPPED="uptime-kuma karakeep authelia ryot app-backend"
trap 'docker start $STOPPED >/dev/null; rm -rf "$TMP"' EXIT

openssl enc -d -aes-256-cbc -pbkdf2 -pass env:PASS -in "$FILE" | tar xz -C "$TMP"

docker stop $STOPPED >/dev/null
for db in customapp_db ryot_db; do
    docker exec -i app-db sh -c "psql -q -v ON_ERROR_STOP=1 -U \"\$POSTGRES_USER\" $db" < "$TMP/$db.sql" >/dev/null
done
for item in uptime-kuma:/app/data karakeep:/data authelia:/data; do
    name=${item%%:*}; dir=${item#*:}
    docker run --rm -i --volumes-from "$name" alpine:3.20 sh -c "find $dir -mindepth 1 -delete && tar xz -C $dir" < "$TMP/$name.tar.gz"
done
echo "Restore klaar."
