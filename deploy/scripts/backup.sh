#!/usr/bin/env bash
# Backup diário do banco de um ambiente.  Uso: backup.sh <staging|production>
# Crontab:  0 4 * * * ~/devmania/scripts/backup.sh production >> ~/devmania/backups/backup.log 2>&1
set -euo pipefail

STACK="${1:?uso: backup.sh <staging|production>}"
ROOT="${DEVMANIA_ROOT:-$HOME/devmania}"
RETENTION_DAYS="${RETENTION_DAYS:-14}"
DEST="${ROOT}/backups/${STACK}"
STAMP="$(date +%Y%m%d-%H%M%S)"
FILE="${DEST}/devmania-${STACK}-${STAMP}.sql.gz"

mkdir -p "$DEST"
chmod 700 "${ROOT}/backups" "$DEST"

# A senha fica só dentro do container (variável MYSQL_ROOT_PASSWORD), não na linha de comando do host.
cd "${ROOT}/${STACK}"
docker compose -p "devmania-${STACK}" exec -T mysql \
  sh -c 'exec mysqldump -uroot -p"$MYSQL_ROOT_PASSWORD" --single-transaction --routines --triggers --set-gtid-purged=OFF --default-character-set=utf8mb4 devmania' \
  | gzip > "$FILE"

chmod 600 "$FILE"
echo "$(date -Is) backup criado: ${FILE} ($(du -h "$FILE" | cut -f1))"

find "$DEST" -name "devmania-${STACK}-*.sql.gz" -mtime "+${RETENTION_DAYS}" -delete

# Cópia para fora da VPS (escolha o destino):  rclone copy "$FILE" "remoto:devmania-backups/${STACK}/"
