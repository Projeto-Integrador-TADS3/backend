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

## Deploy na AWS (EC2 única)

Roda MySQL, API e front na mesma instância, com `docker-compose.prod.yml`. As variáveis estão em
`.env.prod.example`.

### Atualizar o que já está no ar (dia a dia)

1. **Inicie o lab** no AWS Academy (*Start Lab*) e espere o indicador ficar verde. Se a EC2 estava parada,
   ela volta sozinha em 1 a 2 minutos, com o mesmo endereço (IP elástico).
2. **Renove as credenciais** (elas expiram a cada ~4 h): em *AWS Details* → *AWS CLI* → *Show*, selecione e
   copie o bloco inteiro (de `[default]` até o fim do `aws_session_token`) e rode:

   ```bash
   cd backend
   ./scripts/refresh-aws-creds.sh
   ```

3. **Faça o deploy**:

   ```bash
   ./scripts/deploy-aws.sh          # envia o código desta pasta e reconstrói a stack
   ./scripts/deploy-aws.sh --seed   # idem, e recarrega os dados de demonstração
   ```

   O script empacota o back-end e o front, envia ao S3, manda a instância baixar o pacote e rodar
   `docker compose up -d --build` (pelo SSM, sem SSH), espera terminar e testa
   `http://<ip>/api/health/check`. As migrações do banco rodam sozinhas quando a API sobe. Leva de 3 a 6 minutos.

Se algo falhar, o script diz em qual etapa. Para ver os logs da instância:

```bash
aws ssm send-command --instance-ids <id> --document-name AWS-RunShellScript \
  --parameters 'commands=["docker logs --tail 60 easy_api"]' --query Command.CommandId --output text
aws ssm get-command-invocation --command-id <CommandId> --instance-id <id> --query StandardOutputContent --output text
```

(`docker logs easy_web`, `easy_mysql` e `tail /var/log/easy-redeploy.log` funcionam do mesmo jeito.)

Notas:

- O `.env.prod` (senhas e chave do JWT) fica só na instância e no bucket de deploy; o script o preserva e nunca o
  envia do seu computador.
- O banco fica num volume Docker da instância (`mysql_data`); reconstruir a stack não apaga os dados. Resetar o lab
  apaga tudo (buckets, instância e IP), e aí vale o roteiro de criação abaixo.
- Fotos de equipamento vão para o S3, com o perfil da instância; não há chave AWS para renovar na EC2.
- Antes de divulgar o endereço de um ambiente novo, crie o Admin inicial (veja o README do back-end), porque com o
  banco vazio qualquer pessoa conseguiria fazer esse cadastro.

### Criar o ambiente do zero

1. Credenciais do lab atualizadas em `~/.aws/credentials` e dois buckets privados: o de fotos
   (`./setup-s3.sh <bucket-fotos>`) e um de deploy (`aws s3api create-bucket --bucket <bucket-deploy>`).
2. Crie `.env.prod` a partir de `../.env.prod.example` (gere segredos com `openssl rand -hex 24` e
   `openssl rand -base64 48`) e envie: `aws s3 cp .env.prod s3://<bucket-deploy>/.env.prod`.
3. Empacote e envie o código: `./package-for-aws.sh <bucket-deploy>`.
4. Crie a EC2 (Amazon Linux 2023, `t3.medium` ou maior, 30 GB) com o perfil `LabInstanceProfile`,
   `HttpPutResponseHopLimit=2` (para os containers alcançarem as credenciais da instância), a tag `Name=easy-prod`,
   um security group com a porta 80 aberta e `ec2-user-data.sh` como user-data
   (troque `__DEPLOY_BUCKET__` pelo nome do bucket de deploy). Associe um IP elástico.
5. Acompanhe com `aws ssm send-command` lendo `/var/log/easy-deploy.log` (termina com `DEPLOY_DONE`).
6. Crie o Admin inicial e, se quiser, rode `./deploy-aws.sh --seed`.

O Learner Lab desliga as instâncias ao fim da sessão (4 h) e as religa no próximo *Start Lab*; os containers sobem
sozinhos (`restart: always`).
