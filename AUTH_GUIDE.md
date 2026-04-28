# 🔐 Guia de Autenticação - Backend TADS3

## Visão Geral

A aplicação implementa autenticação JWT (JSON Web Tokens) com refresh tokens, senhas hasheadas em BCrypt e controle de acesso baseado em roles (RBAC).

---

## 🏗️ Arquitetura

### Fluxo de Autenticação:

```
┌─────────────────┐
│   Frontend      │
└────────┬────────┘
         │ POST /api/auth/login
         ▼
┌─────────────────────────────────────┐
│   AuthController.Login()            │
└─────────────────┬───────────────────┘
                  │ MediatR Send
                  ▼
┌──────────────────────────────────────┐
│   LoginCommandHandler.Handle()       │
└─────────────────┬────────────────────┘
                  │
        ┌─────────┴─────────┐
        ▼                   ▼
  ┌───────────┐    ┌──────────────┐
  │ AuthService   │    TokenService │
  │ (validates)   │    (generates)  │
  └─────────────┘    └──────────────┘
           │              │
           └──────┬───────┘
                  ▼
         ┌──────────────┐
         │ JWT + Claims │
         │ Refresh TK   │
         └──────────────┘
```

---

## 📝 Endpoints de Autenticação

### 1. **Login**

**Endpoint:** `POST /api/auth/login`

**Request:**
```json
{
  "email": "usuario@example.com",
  "password": "senha_segura_123"
}
```

**Response (200 OK):**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "k8vL9nM2pQ5xR8tY3zW6bA9sD4fG7hJ1nM",
  "expiresIn": 1800,
  "user": {
    "id": "123e4567-e89b-12d3-a456-426614174000",
    "name": "João Silva",
    "email": "usuario@example.com",
    "role": "Engenheiro"
  }
}
```

**Response (401 Unauthorized):**
```json
{
  "message": "Invalid email or password"
}
```

---

### 2. **Register**

**Endpoint:** `POST /api/auth/register`

**Request:**
```json
{
  "name": "João Silva",
  "email": "joao@example.com",
  "password": "SenhaForte123!",
  "confirmPassword": "SenhaForte123!"
}
```

**Response (200 OK):**
```json
{
  "id": "123e4567-e89b-12d3-a456-426614174000",
  "name": "João Silva",
  "email": "joao@example.com",
  "role": "Engenheiro"
}
```

**Response (400 Bad Request):**
```json
{
  "message": "Email already exists or registration failed"
}
```

---

## 🔑 Usando o JWT Token

### No Frontend (Requisições Autenticadas):

**Header:**
```
Authorization: Bearer <seu_token_jwt>
```

**Exemplo com Fetch:**
```javascript
const response = await fetch('http://localhost:5000/api/dados', {
  method: 'GET',
  headers: {
    'Authorization': `Bearer ${token}`,
    'Content-Type': 'application/json'
  }
});
```

**Exemplo com Axios:**
```javascript
axios.defaults.headers.common['Authorization'] = `Bearer ${token}`;

// Ou por requisição
axios.get('/api/dados', {
  headers: { 'Authorization': `Bearer ${token}` }
});
```

---

## 🛡️ Protegendo Endpoints

### No Backend (C#):

```csharp
using Microsoft.AspNetCore.Authorization;

[ApiController]
[Route("api/[controller]")]
public class DadosController : ControllerBase
{
    // Requer autenticação (qualquer role)
    [Authorize]
    [HttpGet]
    public IActionResult GetAll()
    {
        return Ok("Dados acessíveis apenas para usuários autenticados");
    }

    // Apenas Admin/Comercial
    [Authorize(Roles = "Admin,Comercial")]
    [HttpPost]
    public IActionResult Create([FromBody] CreateRequest request)
    {
        return Ok("Apenas Admin e Comercial podem criar");
    }

    // Apenas Admin
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id}")]
    public IActionResult Delete(Guid id)
    {
        return Ok("Apenas Admin pode deletar");
    }

    // Público (sem [Authorize])
    [HttpGet("publico")]
    public IActionResult GetPublic()
    {
        return Ok("Qualquer um pode acessar");
    }
}
```

### Acessando Claims do Usuário:

```csharp
[Authorize]
[HttpGet("profile")]
public IActionResult GetProfile()
{
    var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    var email = User.FindFirst(ClaimTypes.Email)?.Value;
    var role = User.FindFirst(ClaimTypes.Role)?.Value;
    var name = User.FindFirst(ClaimTypes.Name)?.Value;

    return Ok(new
    {
        userId,
        email,
        role,
        name
    });
}
```

---

## ⚙️ Configuração

### appsettings.json:

```json
{
  "JwtSettings": {
    "SecretKey": "sua-chave-super-secreta-com-minimo-32-caracteres",
    "Issuer": "backend-tads3",
    "Audience": "frontend-tads3",
    "AccessTokenExpirationMinutes": 30,
    "RefreshTokenExpirationDays": 7
  }
}
```

### Variáveis de Ambiente (Recomendado para Produção):

```bash
export JWT_SECRET_KEY="sua-chave-secreta"
export JWT_ISSUER="backend-tads3"
export JWT_AUDIENCE="frontend-tads3"
```

---

## 🔒 Boas Práticas de Segurança

### ✅ Implementado:
- ✅ Senhas com BCrypt (12 rounds)
- ✅ JWT com expiração curta (30 minutos)
- ✅ Validação de email
- ✅ Validação de força de senha (mínimo 8 caracteres)
- ✅ HTTPS obrigatório em produção
- ✅ CORS configurável

### 🔄 Refresh Token (Próximo):
Para renovar o JWT quando expirar:

```csharp
[HttpPost("refresh-token")]
public async Task<ActionResult<LoginResponse>> RefreshToken([FromBody] RefreshTokenRequest request)
{
    // TODO: Validar refresh token no banco
    // TODO: Gerar novo JWT
    // TODO: Retornar novo token
}
```

### 🚨 Rate Limiting (Proteção contra Brute Force):
```bash
dotnet add package AspNetCoreRateLimit
```

---

## 🧪 Testando no Swagger

1. Acesse `http://localhost:5000/swagger`
2. Clique em "Authorize" no topo
3. Colar o JWT no campo "Value"
4. Fazer requisições aos endpoints protegidos

---

## 📊 Estrutura de Roles

- **Admin**: Acesso total ao sistema
- **Comercial**: Pode gerenciar propostas e clientes
- **Engenheiro**: Pode visualizar equipamentos e serviços

---

## 🐛 Troubleshooting

| Erro | Solução |
|------|---------|
| 401 Unauthorized | JWT expirado ou inválido. Faça login novamente |
| 403 Forbidden | Seu role não tem permissão para essa ação |
| Invalid email format | Email deve estar no formato correto (user@domain.com) |
| Password must be at least 8 characters | Senha muito curta |

---

## 📚 Referências

- [JWT.io](https://jwt.io) - Decodificar tokens JWT
- [Microsoft Identity Docs](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/jwt-authn)
- [BCrypt Best Practices](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html)
