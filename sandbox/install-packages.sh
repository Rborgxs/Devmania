#!/usr/bin/env bash
# Instala no Piston node, python e dotnet. Versões por variável: NODE_VERSION=18.15.0 ./install-packages.sh
set -euo pipefail

PISTON_URL="${PISTON_URL:-http://127.0.0.1:2000}"
NODE_VERSION="${NODE_VERSION:-20.11.1}"
PYTHON_VERSION="${PYTHON_VERSION:-3.12.0}"
DOTNET_VERSION="${DOTNET_VERSION:-5.0.201}"

install() {
  local language="$1" version="$2"
  echo "Instalando ${language} ${version}..."
  curl --fail --silent --show-error -X POST "${PISTON_URL}/api/v2/packages" \
    -H "Content-Type: application/json" \
    -d "{\"language\":\"${language}\",\"version\":\"${version}\"}"
  echo
}

echo "Esperando o Piston em ${PISTON_URL}..."
for _ in $(seq 1 30); do
  if curl --fail --silent "${PISTON_URL}/api/v2/runtimes" > /dev/null; then
    break
  fi
  sleep 2
done

install node "${NODE_VERSION}"
install python "${PYTHON_VERSION}"
install dotnet "${DOTNET_VERSION}"

echo "Runtimes instalados:"
curl --fail --silent "${PISTON_URL}/api/v2/runtimes"
echo

# Teste rápido: o JavaScript precisa responder, porque os duelos dependem dele.
echo "Teste do JavaScript:"
curl --fail --silent -X POST "${PISTON_URL}/api/v2/execute" \
  -H "Content-Type: application/json" \
  -d '{"language":"javascript","version":"*","files":[{"content":"console.log(1 + 1)"}]}'
echo
