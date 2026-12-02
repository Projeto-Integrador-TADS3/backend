#!/usr/bin/env bash
set -euo pipefail

# Atualiza o EASY na EC2 com o código desta pasta, em um comando.
#
#   ./scripts/deploy-aws.sh            # empacota, envia, reconstrói a stack e confere
#   ./scripts/deploy-aws.sh --seed     # além disso, recarrega os dados de demonstração
#
# Pré-requisito: o lab do AWS Academy iniciado (indicador verde) e as credenciais renovadas
# (copie o bloco de AWS Details -> AWS CLI -> Show e rode ./scripts/refresh-aws-creds.sh).
#
# O que ele faz, na ordem:
#   1. confere as credenciais e encontra a instância pela tag Name (padrão: easy-prod);
#   2. empacota back-end e front (package-for-aws.sh) e envia ao bucket de deploy no S3;
#   3. manda a EC2, pelo SSM (sem SSH), baixar o pacote, manter o .env.prod e rodar
#      `docker compose up -d --build`; as migrações do banco rodam sozinhas na subida da API;
#   4. espera terminar e testa http://<ip>/api/health/check.
# Variáveis opcionais: INSTANCE_NAME, DEPLOY_BUCKET, AWS_REGION.

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REGION="${AWS_REGION:-us-east-1}"
INSTANCE_NAME="${INSTANCE_NAME:-easy-prod}"
WITH_SEED=false
case "${1:-}" in
  "") ;;
  --seed) WITH_SEED=true ;;
  *) echo "Opção desconhecida: $1 (use ./scripts/deploy-aws.sh ou ./scripts/deploy-aws.sh --seed)" >&2; exit 2 ;;
esac

say() { printf '\n==> %s\n' "$*"; }
die() { printf '\nErro: %s\n' "$*" >&2; exit 1; }
aws_() { aws --region "$REGION" "$@"; }

# Executa comandos na instância pelo SSM e devolve a saída. Uso: ssm_run <arquivo-json-de-parâmetros>
ssm_run() {
  local id status
  id="$(aws_ ssm send-command --instance-ids "$INSTANCE_ID" --document-name AWS-RunShellScript \
        --parameters "file://$1" --query Command.CommandId --output text)"
  for _ in $(seq 1 90); do
    status="$(aws_ ssm get-command-invocation --command-id "$id" --instance-id "$INSTANCE_ID" \
              --query Status --output text 2>/dev/null || echo Pending)"
    case "$status" in Success|Failed|TimedOut|Cancelled) break ;; esac
    sleep 2
  done
  aws_ ssm get-command-invocation --command-id "$id" --instance-id "$INSTANCE_ID" \
    --query StandardOutputContent --output text
  [ "$status" = "Success" ] || die "o comando na instância terminou com status $status"
}

# Monta o JSON de parâmetros do SSM a partir de linhas de shell (evita problemas de aspas).
ssm_params() { python3 -c 'import json,sys; print(json.dumps({"commands": [l for l in sys.stdin.read().splitlines() if l.strip()]}))' > "$1"; }

say "1/5 Credenciais e instância"
ACCOUNT="$(aws_ sts get-caller-identity --query Account --output text 2>/dev/null)" \
  || die "credenciais da AWS inválidas ou vencidas. Inicie o lab (indicador verde), copie o bloco de AWS Details -> AWS CLI -> Show e rode ./scripts/refresh-aws-creds.sh"
DEPLOY_BUCKET="${DEPLOY_BUCKET:-easy-deploy-$ACCOUNT}"

# Com o lab encerrado o STS ainda aceita as credenciais, mas a AWS nega o uso: por isso o erro é lido aqui.
if ! INSTANCE_ID="$(aws_ ec2 describe-instances \
  --filters "Name=tag:Name,Values=$INSTANCE_NAME" "Name=instance-state-name,Values=running" \
  --query 'Reservations[0].Instances[0].InstanceId' --output text 2>&1)"; then
  case "$INSTANCE_ID" in
    *voc-cancel-cred*|*UnauthorizedOperation*|*"explicit deny"*)
      die "o lab foi encerrado: as credenciais antigas não servem mais. Clique em Start Lab, copie o bloco novo e rode ./scripts/refresh-aws-creds.sh" ;;
    *) die "não consegui consultar a EC2: $INSTANCE_ID" ;;
  esac
fi
if [ -z "$INSTANCE_ID" ] || [ "$INSTANCE_ID" = "None" ]; then
  die "não achei a instância '$INSTANCE_NAME' ligada. Se o lab acabou de iniciar, espere 1 a 2 minutos e rode de novo."
fi
PUBLIC_IP="$(aws_ ec2 describe-instances --instance-ids "$INSTANCE_ID" \
  --query 'Reservations[0].Instances[0].PublicIpAddress' --output text)"
echo "instância $INSTANCE_ID, endereço $PUBLIC_IP, bucket $DEPLOY_BUCKET"

say "2/5 Esperando a instância aceitar comandos (SSM)"
for _ in $(seq 1 60); do
  ping="$(aws_ ssm describe-instance-information --filters "Key=InstanceIds,Values=$INSTANCE_ID" \
          --query 'InstanceInformationList[0].PingStatus' --output text 2>/dev/null || true)"
  [ "$ping" = "Online" ] && break
  sleep 5
done
[ "${ping:-}" = "Online" ] || die "a instância não ficou disponível pelo SSM (confira o perfil LabInstanceProfile)."

say "3/5 Empacotando e enviando o código ao S3"
"$SCRIPT_DIR/package-for-aws.sh" "$DEPLOY_BUCKET"

say "4/5 Reconstruindo a stack na instância (leva alguns minutos)"
PARAMS="$(mktemp)"
trap 'rm -f "$PARAMS"' EXIT
ssm_params "$PARAMS" <<EOF
set -e
mkdir -p /opt/easy
cd /opt/easy
if [ -f backend/.env.prod ]; then cp backend/.env.prod /root/.env.prod.keep; elif [ ! -f /root/.env.prod.keep ]; then aws s3 cp s3://$DEPLOY_BUCKET/.env.prod /root/.env.prod.keep --region $REGION --only-show-errors; fi
# o código novo só substitui o antigo depois de baixado e extraído por inteiro
rm -rf /opt/easy.new
mkdir -p /opt/easy.new
aws s3 cp s3://$DEPLOY_BUCKET/easy.tgz /opt/easy.new/easy.tgz --region $REGION --only-show-errors
tar -xzf /opt/easy.new/easy.tgz -C /opt/easy.new
test -f /opt/easy.new/backend/docker-compose.prod.yml
rm -rf backend frontend easy.tgz
mv /opt/easy.new/backend /opt/easy.new/frontend /opt/easy.new/easy.tgz /opt/easy/
find /opt/easy -name '._*' -delete
cp /root/.env.prod.keep backend/.env.prod
chmod 600 backend/.env.prod
cd backend
rm -f /var/log/easy-redeploy.log
# set +e: sem isso o bloco herdaria o set -e e um build com erro morreria antes de registrar o resultado
(set +e; nohup docker compose -f docker-compose.prod.yml --env-file .env.prod up -d --build > /var/log/easy-redeploy.log 2>&1; echo "REDEPLOY_EXIT \$?" >> /var/log/easy-redeploy.log) > /dev/null 2>&1 &
echo iniciado
EOF
ssm_run "$PARAMS" >/dev/null

ssm_params "$PARAMS" <<'EOF'
tail -n 1 /var/log/easy-redeploy.log 2>/dev/null || true
EOF
for _ in $(seq 1 120); do
  # a saída do SSM termina com linha em branco: pega a última linha que tem texto
  last="$(ssm_run "$PARAMS" | grep -a . | tail -n 1 || true)"
  case "$last" in "REDEPLOY_EXIT "*) break ;; esac
  printf '.'; sleep 8
done
echo
case "${last:-}" in
  "REDEPLOY_EXIT 0") ;;
  "REDEPLOY_EXIT "*)
    ssm_params "$PARAMS" <<'EOF'
grep -a -v '^REDEPLOY_EXIT' /var/log/easy-redeploy.log | tail -n 30
EOF
    ssm_run "$PARAMS" >&2 || true
    die "a reconstrução falhou (${last#REDEPLOY_EXIT }). O fim do log está acima; os containers anteriores normalmente continuam no ar." ;;
  *) die "a reconstrução não terminou a tempo. Veja o log: /var/log/easy-redeploy.log na instância." ;;
esac

say "5/5 Conferindo"
ok=false
for _ in $(seq 1 40); do
  if [ "$(curl -s -o /dev/null -m 5 -w '%{http_code}' "http://$PUBLIC_IP/api/health/check")" = "200" ]; then ok=true; break; fi
  sleep 5
done
$ok || die "a API não respondeu em http://$PUBLIC_IP/api/health/check. Veja os logs: docker logs easy_api (na instância, via SSM)."

if $WITH_SEED; then
  say "Recarregando os dados de demonstração"
  ssm_params "$PARAMS" <<'EOF'
cd /opt/easy/backend
set -a; . ./.env.prod; set +a
SEED_CONTAINER=easy_mysql SEED_API_CONTAINER=easy_api SEED_PASSWORD="$MYSQL_PASSWORD" bash scripts/run-seed.sh > /tmp/easy-seed.log 2>&1; rc=$?
grep -a -v Warning /tmp/easy-seed.log | tail -n 6
exit $rc
EOF
  ssm_run "$PARAMS"
fi

ssm_params "$PARAMS" <<'EOF'
docker ps --format '{{.Names}}  {{.Status}}'
EOF
ssm_run "$PARAMS"
printf '\nPronto: http://%s\n' "$PUBLIC_IP"
