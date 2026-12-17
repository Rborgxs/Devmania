#!/usr/bin/env bash
# Atualiza um ambiente na VPS. Chamado pelo pipeline (deploy.yml) por SSH, dentro da pasta do
# ambiente (~/devmania/staging ou ~/devmania/production), que já tem docker-compose.yml, .env e
# o migration bundle (efbundle) da versão nova.
#
# Ordem (seção 15.4): baixa as imagens → garante o MySQL de pé → aplica as migrations → sobe a
# API, o Workers e o front novos → confere o /health.
set -euo pipefail

cd "$(dirname "$0")"

STACK="$(grep -E '^STACK=' .env | cut -d= -f2- | tr -d '"')"
if [[ "$STACK" != "staging" && "$STACK" != "production" ]]; then
  echo "STACK inválido no .env: '${STACK}' (use staging ou production)." >&2
  exit 1
fi
PROJECT="devmania-${STACK}"
compose() { docker compose -p "$PROJECT" "$@"; }

echo "==> ${PROJECT}: baixando imagens"
compose pull api workers front

echo "==> ${PROJECT}: banco"
compose up -d --wait mysql

echo "==> ${PROJECT}: migrations"
chmod +x efbundle
compose run --rm migrate

echo "==> ${PROJECT}: subindo API, Workers e front"
compose up -d --remove-orphans api workers front

echo "==> ${PROJECT}: conferindo o /health"
for attempt in $(seq 1 20); do
  if docker run --rm --network edge curlimages/curl:8.11.1 -fsS "http://${STACK}-api:8080/health" > /dev/null 2>&1; then
    echo "API saudável."
    docker image prune -f > /dev/null
    exit 0
  fi
  sleep 5
done

echo "A API não respondeu saudável no /health. Logs recentes:" >&2
compose logs --tail 80 api >&2
exit 1
