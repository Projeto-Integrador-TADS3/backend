# S3 Setup Scripts

Provisiona bucket S3 privado + lifecycle para fotos de equipamento.

## Uso

### Learner Lab (default)

A role `voclabs` do Learner Lab não tem permissões IAM. Use as próprias
credenciais temporárias do lab.

```bash
# 1. Pegar creds em AWS Academy → "AWS Details" → "AWS CLI"
#    Colar em ~/.aws/credentials:
#
#    [default]
#    aws_access_key_id = ASIA...
#    aws_secret_access_key = ...
#    aws_session_token = FwoG...

# 2. Rodar setup (sem --create-iam)
./scripts/setup-s3.sh <bucket-name-unico-globalmente> us-east-1
```

Bucket S3 namespace é global — escolha nome único (ex: `fotos-equipamento-pi-<suas-iniciais>`).

### Ambiente com IAM completo (produção / conta pessoal)

```bash
./scripts/setup-s3.sh <bucket-name> us-east-1 --create-iam
```

Cria IAM user `pi-backend-s3` com policy scoped ao bucket (ver `s3-policy.json`).
Imprime AccessKeyId + Secret no final.

## O que o script faz

1. Cria bucket privado (`BlockPublicAccess` em todas as flags)
2. Aplica lifecycle rule `purge-deleted-photos` (objetos com tag `deleted=true` expiram em 30 dias)
3. (Opcional) Cria IAM user + access key

## Variáveis de ambiente para o backend

```bash
export AWS_REGION=us-east-1
export Aws__BucketName=<bucket-name>
# Creds: lidas automaticamente de ~/.aws/credentials
# OU para produção com IAM user:
# export AWS_ACCESS_KEY_ID=...
# export AWS_SECRET_ACCESS_KEY=...
```

## Refresh de credenciais Learner Lab

Creds do lab expiram em ~4h. Quando renovar via console AWS Academy, atualize
`~/.aws/credentials` (aws_session_token incluso) antes de rodar o backend.
