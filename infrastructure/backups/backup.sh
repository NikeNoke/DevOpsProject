#!/bin/bash
# Versleutelde backup van beide databases en alle app-data.
set -euo pipefail
export MSYS_NO_PATHCONV=1   # Git Bash op Windows: paden niet herschrijven
cd "$(dirname "$0")/../.."

PASS=$(grep '^BACKUP_PASSWORD=' .env | cut -d= -f2- | tr -d '\r')
[ -n "$PASS" ] || { echo "BACKUP_PASSWORD ontbreekt in .env"; exit 1; }
export PASS

STAMP=$(date +%Y-%m-%d_%H-%M-%S)
TMP=$(mktemp -d)
mkdir -p backups
STOPPED="uptime-kuma karakeep authelia"
cleanup() { docker start $STOPPED >/dev/null; rm -rf "$TMP"; }
trap cleanup EXIT

for db in customapp_db ryot_db; do
    docker exec app-db sh -c "pg_dump --clean --if-exists -U \"\$POSTGRES_USER\" $db" > "$TMP/$db.sql"
done

# Kort stoppen zodat de SQLite-bestanden consistent zijn
docker stop $STOPPED >/dev/null
for item in uptime-kuma:/app/data karakeep:/data authelia:/data; do
    name=${item%%:*}
    docker run --rm --volumes-from "$name" alpine:3.20 tar cz -C "${item#*:}" . > "$TMP/$name.tar.gz"
done

tar cz -C "$TMP" . | openssl enc -aes-256-cbc -pbkdf2 -salt -pass env:PASS > "backups/backup_$STAMP.tar.gz.enc"
echo "Backup klaar: backups/backup_$STAMP.tar.gz.enc"

# Optionele tweede kopie buiten deze schijf/pc, bv. een OneDrive-map
COPY_DIR=$(grep '^BACKUP_COPY_DIR=' .env | cut -d= -f2- | tr -d '\r' || true)
if [ -n "$COPY_DIR" ]; then cp "backups/backup_$STAMP.tar.gz.enc" "$COPY_DIR/"; echo "Kopie in $COPY_DIR"; fi
