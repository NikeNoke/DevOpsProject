#!/bin/bash
set -e

TIMESTAMP=$(date +"%Y-%m-%d_%H-%M-%S")
BACKUP_DIR="./backups"
mkdir -p "$BACKUP_DIR"

# Laad variabelen uit .env
source .env

echo "Start database backup op $TIMESTAMP..."
docker exec app-db pg_dump -U "$POSTGRES_USER" "$POSTGRES_DB" | gzip > "$BACKUP_DIR/db_backup_$TIMESTAMP.sql.gz"

echo "Backup voltooid: $BACKUP_DIR/db_backup_$TIMESTAMP.sql.gz"
# Tip: Gebruik rclone of rsync om dit versleuteld naar externe opslag te kopiëren!
