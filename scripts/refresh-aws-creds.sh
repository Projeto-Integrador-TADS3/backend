#!/usr/bin/env bash
set -euo pipefail

# Uso: ./scripts/refresh-aws-creds.sh            (lê da área de transferência: macOS pbpaste, Linux xclip/wl-paste)
#      cat bloco.txt | ./scripts/refresh-aws-creds.sh --stdin   (ou por stdin)
#
# Renova as credenciais temporárias do AWS Academy Learner Lab (expiram em ~4h):
#   1. No curso: Start Lab -> "AWS Details" -> "AWS CLI" -> Show, e copie o bloco [default].
#   2. Rode este script. Ele valida o formato, confere com o STS, atualiza ~/.aws/credentials e o .env
#      do back-end e reinicia a API local se ela estiver rodando com STORAGE_PROVIDER=S3.
# Nada é impresso além do resultado: os valores nunca aparecem no terminal.
#
# Dica: com STORAGE_PROVIDER=Local (padrão do docker-compose de desenvolvimento) as fotos não usam a AWS
# e este script só é necessário para testar o S3 de verdade.

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ENV_FILE="${ENV_FILE:-$SCRIPT_DIR/../.env}"
CREDS_FILE="${AWS_SHARED_CREDENTIALS_FILE:-$HOME/.aws/credentials}"
API_CONTAINER="${API_CONTAINER:-backend_tads3_api}"

read_clipboard() {
  if command -v pbpaste >/dev/null; then pbpaste
  elif command -v wl-paste >/dev/null; then wl-paste
  elif command -v xclip >/dev/null; then xclip -selection clipboard -o
  else echo "Sem acesso à área de transferência: use  $0 --stdin  com o bloco no stdin" >&2; return 1; fi
}

# Padrão: área de transferência. Só lê o stdin com --stdin (ex.: cat bloco.txt | ./refresh-aws-creds.sh --stdin).
# Ler o stdin sempre travaria em ambientes sem terminal, onde ele nunca fecha.
if [ "${1:-}" = "--stdin" ]; then BLOCK="$(cat)"; else BLOCK="$(read_clipboard)"; fi

get() { printf '%s\n' "$BLOCK" | sed -n "s/^$1=//p" | head -1 | tr -d '[:space:]'; }
KEY_ID="$(get aws_access_key_id)"
SECRET="$(get aws_secret_access_key)"
TOKEN="$(get aws_session_token)"

if [ -z "$KEY_ID" ] || [ -z "$SECRET" ] || [ -z "$TOKEN" ]; then
  echo "Bloco inválido: faltam aws_access_key_id, aws_secret_access_key ou aws_session_token." >&2
  echo "Copie o bloco inteiro de AWS Details -> AWS CLI -> Show e rode de novo." >&2
  exit 1
fi

# Valida no STS ANTES de gravar: um bloco vencido ou copiado errado não pode sobrescrever credenciais boas.
if command -v aws >/dev/null; then
  if ACCOUNT="$(AWS_ACCESS_KEY_ID="$KEY_ID" AWS_SECRET_ACCESS_KEY="$SECRET" AWS_SESSION_TOKEN="$TOKEN" \
      AWS_SHARED_CREDENTIALS_FILE=/dev/null AWS_CONFIG_FILE=/dev/null AWS_DEFAULT_REGION=us-east-1 \
      aws sts get-caller-identity --query Account --output text 2>/dev/null)"; then
    echo "-> credenciais válidas (conta $ACCOUNT)"
  else
    echo "O STS recusou essas credenciais; nada foi alterado. O lab está iniciado (indicador verde) e o bloco foi copiado inteiro?" >&2
    exit 1
  fi
fi

mkdir -p "$(dirname "$CREDS_FILE")"
[ -f "$CREDS_FILE" ] && cp "$CREDS_FILE" "$CREDS_FILE.bak"
umask 077
printf '[default]\naws_access_key_id=%s\naws_secret_access_key=%s\naws_session_token=%s\n' "$KEY_ID" "$SECRET" "$TOKEN" > "$CREDS_FILE"
chmod 600 "$CREDS_FILE"
echo "-> $CREDS_FILE atualizado"

# .env do docker-compose: troca as três linhas, sem tocar no resto (e sem criar o arquivo do zero).
if [ -f "$ENV_FILE" ]; then
  python3 - "$ENV_FILE" "$KEY_ID" "$SECRET" "$TOKEN" <<'PY'
import re, sys
path, key_id, secret, token = sys.argv[1:5]
values = {"AWS_ACCESS_KEY_ID": key_id, "AWS_SECRET_ACCESS_KEY": secret, "AWS_SESSION_TOKEN": token}
lines = open(path).read().splitlines()
seen = set()
for i, line in enumerate(lines):
    m = re.match(r"^([A-Z_]+)=", line)
    if m and m.group(1) in values:
        lines[i] = f"{m.group(1)}={values[m.group(1)]}"
        seen.add(m.group(1))
lines += [f"{k}={v}" for k, v in values.items() if k not in seen]
open(path, "w").write("\n".join(lines) + "\n")
PY
  echo "-> $ENV_FILE atualizado"
else
  echo "(sem $ENV_FILE: copie .env.example para .env se usar docker compose)"
fi

# A API lê as credenciais ao subir, então só reinicia se estiver rodando com S3.
if command -v docker >/dev/null && docker ps --format '{{.Names}}' | grep -qx "$API_CONTAINER"; then
  PROVIDER="$(docker exec "$API_CONTAINER" printenv Storage__Provider 2>/dev/null || echo S3)"
  if [ "$PROVIDER" = "S3" ]; then
    (cd "$SCRIPT_DIR/.." && docker compose up -d --no-build --force-recreate api >/dev/null)
    echo "-> API reiniciada com as novas credenciais"
  else
    echo "(API usa armazenamento $PROVIDER: não precisa reiniciar)"
  fi
fi
