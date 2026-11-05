#!/usr/bin/env bash
# Carrega dados de demonstração no MySQL do docker-compose.
# Uso:  ./scripts/run-seed.sh            # dados de demonstração
#       ./scripts/run-seed.sh --volume   # demonstração + 250 propostas de carga
# Pré-requisitos: API já iniciada (tabelas criadas) e um usuário Admin cadastrado.
set -euo pipefail

DIR="$(cd "$(dirname "$0")" && pwd)"
CONTAINER="${SEED_CONTAINER:-backend_tads3_mysql}"
API_CONTAINER="${SEED_API_CONTAINER:-backend_tads3_api}"
DATABASE="${SEED_DATABASE:-backend_tads3}"
DB_USER="${SEED_USER:-tads3user}"
DB_PASSWORD="${SEED_PASSWORD:-tads3password}"

run_sql() {
  echo "-> $(basename "$1")"
  docker exec -i "$CONTAINER" mysql --default-character-set=utf8mb4 -u"$DB_USER" -p"$DB_PASSWORD" "$DATABASE" < "$1"
}

run_sql "$DIR/seed-demo-data.sql"
if [ "${1:-}" = "--volume" ]; then
  run_sql "$DIR/seed-many-proposals.sql"
fi

# Reiniciar a API gera o histórico inicial de versões dos cadastros inseridos.
if docker ps --format '{{.Names}}' | grep -qx "$API_CONTAINER"; then
  docker restart "$API_CONTAINER" >/dev/null && echo "API reiniciada para gerar o histórico de versões."
fi

echo "Dados de demonstração carregados."
