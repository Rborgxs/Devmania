#!/usr/bin/env bash
# Backup diário do banco de um ambiente (seção 15.4), com retenção local.
#
# Uso: backup.sh <staging|production>
# Agendar no crontab do usuário do deploy (exemplo: todo dia às 4h, só produção):
#   0 4 * * * ~/devmania/scripts/backup.sh production >> ~/devmania/backups/backup.log 2>&1
#
# A seção 15.4 pede o backup guardado FORA da VPS. O destino ainda não foi escolhido: veja o
# trecho "ENVIO PARA FORA DA VPS" no fim do script.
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

# ---------- ENVIO PARA FORA DA VPS ----------
# Escolha um destino (bucket S3 compatível, outro servidor por rsync...) e descomente, por exemplo:
#   rclone copy "$FILE" "remoto:devmania-backups/${STACK}/"
# Teste a restauração de tempos em tempos:
#   gunzip -c arquivo.sql.gz | docker compose -p devmania-staging exec -T mysql sh -c 'mysql -uroot -p"$MYSQL_ROOT_PASSWORD" devmania'
