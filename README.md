# Quickstart — Backend API (rápido)

Objetivo: rodar a API em Docker e testar registro, login e refresh de token.

Pré-requisitos
- Docker & Docker Compose instalados

Rodando a API
1. Build e start (background):

```bash
docker compose up --build -d
```

2. Ver logs da API (opcional):

```bash
docker compose logs api --tail 200
```

Verificando o banco

```bash
docker exec -i backend_tads3_mysql mysql -u tads3user -ptads3password -D backend_tads3 -e "SHOW TABLES;"
```

Testes rápidos (exemplos)

Usando curl:

```bash
# Registrar
curl -s -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"name":"Test User","email":"test@example.com","password":"Password123!","confirmPassword":"Password123!"}'

# Login
curl -s -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"Password123!"}'

# Refresh (substitua <token> pelo refreshToken retornado)
curl -s -X POST http://localhost:5000/api/auth/refresh \
  -H "Content-Type: application/json" \
  -d '{"refreshToken":"<token>"}'
```

Usando PowerShell (exemplo usado durante desenvolvimento):

```powershell
$guid = [guid]::NewGuid().ToString();
$email = "$($guid)@example.com";
$registerBody = @{ name="Test User"; email=$email; password="Password123!"; confirmPassword="Password123!" } | ConvertTo-Json;
Invoke-RestMethod -Uri 'http://localhost:5000/api/auth/register' -Method Post -Body $registerBody -ContentType 'application/json'

# Depois faça login e use o refreshToken retornado para testar /api/auth/refresh
```

Parar os containers

```bash
docker compose down
```


