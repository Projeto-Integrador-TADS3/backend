#!/bin/bash
# Inicialização da EC2 (Amazon Linux 2023): instala Docker, baixa o pacote do S3 e sobe a stack.
# Use como user-data ao criar a instância (veja scripts/README.md, seção "Deploy na AWS").
# Substitua DEPLOY_BUCKET abaixo, ou exporte a variável antes de gerar o user-data.
# Log: /var/log/easy-deploy.log

exec > /var/log/easy-deploy.log 2>&1
set -euxo pipefail

DEPLOY_BUCKET="${DEPLOY_BUCKET:-__DEPLOY_BUCKET__}"
REGION="${AWS_REGION:-us-east-1}"
APP_DIR=/opt/easy
PLUGINS=/usr/local/lib/docker/cli-plugins

# Memória extra: o build do .NET e do front ao mesmo tempo estoura 2 GB em instâncias pequenas.
if ! swapon --show | grep -q /swapfile; then
  fallocate -l 2G /swapfile
  chmod 600 /swapfile
  mkswap /swapfile
  swapon /swapfile
fi

dnf install -y docker
systemctl enable --now docker

# O Amazon Linux não traz o Compose nem o buildx, e o `compose build` exige buildx 0.17+.
mkdir -p "$PLUGINS"
curl -fsSL https://github.com/docker/compose/releases/download/v2.32.4/docker-compose-linux-x86_64 -o "$PLUGINS/docker-compose"
curl -fsSL https://github.com/docker/buildx/releases/download/v0.19.3/buildx-v0.19.3.linux-amd64 -o "$PLUGINS/docker-buildx"
chmod +x "$PLUGINS/docker-compose" "$PLUGINS/docker-buildx"

# Pacote do código e segredos ficam num bucket privado, lidos pelo perfil da instância.
rm -rf "$APP_DIR" && mkdir -p "$APP_DIR"
cd "$APP_DIR"
aws s3 cp "s3://$DEPLOY_BUCKET/easy.tgz" easy.tgz --region "$REGION" --only-show-errors
tar -xzf easy.tgz
aws s3 cp "s3://$DEPLOY_BUCKET/.env.prod" backend/.env.prod --region "$REGION" --only-show-errors
chmod 600 backend/.env.prod

# Segurança: nenhum arquivo de metadados do macOS pode ir para o build (o compilador os lê como código).
find "$APP_DIR" -name '._*' -delete

cd backend
docker compose -f docker-compose.prod.yml --env-file .env.prod up -d --build
echo DEPLOY_DONE
