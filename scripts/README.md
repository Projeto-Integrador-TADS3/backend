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

## Credenciais do Learner Lab (expiram em ~4h)

Na **EC2** não há o que renovar: a API usa o perfil da instância (`LabInstanceProfile`), que troca as
credenciais sozinho. Só o **desenvolvimento local** depende das chaves do bloco "AWS CLI".

Por isso o `docker-compose.yml` de desenvolvimento guarda as fotos em disco (`STORAGE_PROVIDER=Local`,
padrão) e não usa a AWS. Para testar o S3 de verdade no local:

1. No curso: **Start Lab** → **AWS Details** → **AWS CLI** → **Show** e copie o bloco `[default]`.
2. Rode `./scripts/refresh-aws-creds.sh`. Ele lê da área de transferência (ou do stdin, com `--stdin`),
   valida o formato, atualiza `~/.aws/credentials` e o `.env`, confere com o STS e reinicia a API se
   ela estiver com `STORAGE_PROVIDER=S3`. Os valores nunca aparecem no terminal.
3. Defina `STORAGE_PROVIDER=S3` e `AWS_BUCKET_NAME` no `.env`.

Fotos enviadas no modo `Local` não aparecem no `S3` e vice-versa: cada provedor tem o seu armazenamento.
