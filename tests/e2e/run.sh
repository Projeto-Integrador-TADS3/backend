#!/usr/bin/env bash
# Testes ponta a ponta da API contra um MySQL real, em containers descartáveis.
# Uso:  ./tests/e2e/run.sh            (todas as baterias)
#       ./tests/e2e/run.sh seguranca  (só uma: legado | paineis | seguranca)
# Requer Docker e python3. Não usa nada instalado além disso.
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"
BACKEND="$(cd "$HERE/../.." && pwd)"
NET=easy-e2e
DB=easy-e2e-mysql
API=easy-e2e-api
PORT="${E2E_PORT:-5099}"
SDK=mcr.microsoft.com/dotnet/sdk:8.0
CONN="Server=$DB;Port=3306;Database=easy_e2e;User=root;Password=root;CharSet=utf8mb4;"
export E2E_API="http://localhost:$PORT" E2E_DB_CONTAINER="$DB"
ONLY="${1:-}"

cleanup() { docker rm -f "$API" "$DB" >/dev/null 2>&1 || true; docker network rm "$NET" >/dev/null 2>&1 || true; }
trap cleanup EXIT
cleanup
docker network create "$NET" >/dev/null
docker run -d --name "$DB" --network "$NET" -e MYSQL_ROOT_PASSWORD=root -e MYSQL_DATABASE=easy_e2e \
  mysql:8.0 --character-set-server=utf8mb4 >/dev/null
# Na primeira subida o MySQL roda um servidor temporário (sem rede) para se configurar;
# só o servidor final aceita TCP. Esperar pela conexão TCP evita pegar o temporário.
until docker exec "$DB" mysql -h127.0.0.1 --protocol=TCP -uroot -proot -e "SELECT 1" >/dev/null 2>&1; do sleep 2; done

reset_db() {
  docker stop "$API" >/dev/null 2>&1 || true
  docker exec "$DB" mysql -uroot -proot -e "DROP DATABASE IF EXISTS easy_e2e; CREATE DATABASE easy_e2e CHARACTER SET utf8mb4;" 2>/dev/null
}

start_api() {
  if docker ps -a --format '{{.Names}}' | grep -qx "$API"; then
    docker start "$API" >/dev/null
  else
    docker run -d --name "$API" --network "$NET" -p "$PORT:5000" -v "$BACKEND":/src -w /src \
      -v easy-e2e-nuget:/root/.nuget/packages -e ASPNETCORE_ENVIRONMENT=Development -e ASPNETCORE_URLS=http://+:5000 \
      -e "ConnectionStrings__DefaultConnection=$CONN" -e AWS_ACCESS_KEY_ID=x -e AWS_SECRET_ACCESS_KEY=x \
      -e Aws__BucketName=e2e "$SDK" dotnet run --no-launch-profile >/dev/null
  fi
  for _ in $(seq 1 120); do curl -sf "$E2E_API/api/health/check" >/dev/null && return; sleep 3; done
  echo "API não subiu"; docker logs --tail 50 "$API"; exit 1
}

bcrypt_hash() {
  if command -v htpasswd >/dev/null; then htpasswd -bnBC 12 "" 'Password123!' | tr -d ':\n'
  else docker run --rm httpd:2.4-alpine htpasswd -bnBC 12 "" 'Password123!' | tr -d ':\n'; fi
}

run_legacy() {
  echo "== Propostas + upgrade de banco legado"
  reset_db
  # Leva o banco à última migration ANTES das mudanças de propostas e insere dados no formato antigo.
  docker run --rm --network "$NET" -v "$BACKEND":/src -w /src -v easy-e2e-nuget:/root/.nuget/packages \
    -e "ConnectionStrings__DefaultConnection=$CONN" "$SDK" bash -c \
    'dotnet tool install --global dotnet-ef --version 8.0.11 >/dev/null && export PATH="$PATH:/root/.dotnet/tools" && dotnet ef database update 20260910002515_ImplementCommercialRequirements >/dev/null'
  docker exec -i "$DB" mysql -uroot -proot --default-character-set=utf8mb4 easy_e2e < "$HERE/seed_legado.sql" 2>/dev/null
  HASH="$(bcrypt_hash)"
  docker exec "$DB" mysql -uroot -proot easy_e2e -e \
    "UPDATE Users SET Role='Admin', PasswordHash='$HASH', Email='admin@t.com', Name='Admin Teste' WHERE Email='legado@x.com';" 2>/dev/null
  start_api   # aplica as migrations novas sobre os dados antigos
  python3 -I "$HERE/bootstrap_users.py" >/dev/null
  python3 -I "$HERE/test_propostas_legado.py"
}

run_paineis() {
  echo "== Painéis e listagem"
  reset_db; start_api
  python3 -I "$HERE/bootstrap_users.py" >/dev/null
  python3 -I "$HERE/test_paineis.py"
}

run_seguranca() {
  echo "== Segurança"
  reset_db; start_api
  python3 -I "$HERE/test_seguranca.py"
}

case "$ONLY" in
  legado) run_legacy ;;
  paineis) run_paineis ;;
  seguranca) run_seguranca ;;
  "") run_legacy; run_paineis; run_seguranca ;;
  *) echo "Bateria desconhecida: $ONLY (use legado | paineis | seguranca)"; exit 2 ;;
esac
echo "Todas as baterias passaram."
