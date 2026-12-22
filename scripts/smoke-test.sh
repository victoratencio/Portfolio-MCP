#!/usr/bin/env bash
# Llama a get_database_status en el MCP server y exige que la base esté disponible.
# Uso: scripts/smoke-test.sh https://mi-mcp.onrender.com
set -euo pipefail

url="${1:?Falta la URL del MCP server}"

for attempt in 1 2 3; do
  response=$(curl -sS --max-time 120 "${url%/}/mcp" \
    -H 'Content-Type: application/json' \
    -H 'Accept: application/json, text/event-stream' \
    -d '{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"get_database_status","arguments":{}}}') || response=""

  if grep -q '"structuredContent":{"available":true' <<<"$response"; then
    echo "MCP, API y base de datos responden."
    exit 0
  fi

  echo "Intento $attempt sin éxito."
  if [ "$attempt" -lt 3 ]; then sleep "${RETRY_DELAY:-15}"; fi
done

echo "El smoke test falló. Última respuesta: ${response:-ninguna}" >&2
exit 1
