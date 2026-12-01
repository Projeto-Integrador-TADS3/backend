#!/usr/bin/env bash
set -euo pipefail

# Uso: ./package-for-aws.sh <deploy-bucket> [pasta-de-saida]
#
# Empacota o back-end e o front-end (sem artefatos de build, testes nem segredos) em easy.tgz e
# envia para o bucket privado de deploy. O .env.prod NÃO é gerado aqui: crie-o a partir de
# .env.prod.example e envie com `aws s3 cp .env.prod s3://<bucket>/.env.prod`.
# A instância baixa os dois arquivos pelo ec2-user-data.sh.

BUCKET="${1:?Uso: $0 <deploy-bucket> [pasta-de-saida]}"
OUT="${2:-$(mktemp -d)}"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
PKG="$OUT/pkg"

rm -rf "$PKG" && mkdir -p "$PKG/backend" "$PKG/frontend/easy-web"

rsync -a \
  --exclude bin --exclude obj --exclude logs --exclude tests \
  --exclude '.env' --exclude '.env.prod' --exclude '.codegraph' --exclude '.git' \
  "$ROOT/backend/" "$PKG/backend/"
rsync -a \
  --exclude node_modules --exclude dist --exclude '.env*' \
  "$ROOT/frontend/easy-web/" "$PKG/frontend/easy-web/"

# O tar do macOS inclui arquivos ._* (metadados) que quebram o build do .NET na instância.
find "$PKG" -name '._*' -delete
COPYFILE_DISABLE=1 tar --no-xattrs -czf "$OUT/easy.tgz" -C "$PKG" . 2>/dev/null \
  || tar -czf "$OUT/easy.tgz" -C "$PKG" .

if tar -tzf "$OUT/easy.tgz" | grep -q '/\._'; then
  echo "Erro: o pacote ainda contém arquivos ._*" >&2
  exit 1
fi

aws s3 cp "$OUT/easy.tgz" "s3://$BUCKET/easy.tgz" --only-show-errors
echo "Pacote enviado: s3://$BUCKET/easy.tgz ($(du -h "$OUT/easy.tgz" | cut -f1))"
