# Cartões Kanban prontos para colar

Copie cada cartão abaixo e cole no GitHub Projects/Issues como descrito.

---

## Cartão 1 — Backend: Listagem de Equipamentos com paginação, filtros e ordenação

- **Descrição:** Implementar endpoint `GET /api/equipments` que retorna listagem paginada de equipamentos. Suportar parâmetros: `page`, `pageSize`, `q` (busca por texto em nome/model), `manufacturerId`, `status` e `sort` (coluna + direção). Implementação preferencial: server-side pagination usando `AppDbContext.Equipments`.
- **Critérios de aceite:**
  - Retorna JSON com `items`, `totalCount`, `page`, `pageSize`.
  - `q` realiza busca case-insensitive por `name` e `model`.
  - Filtros `manufacturerId` e `status` produzem resultados corretos.
  - Ordenação por `name`, `createdAt` e `manufacturer` funciona conforme `sort`.
  - Dados vêm do banco (sem uso de mocks).
- **Labels:** backend, api, enhancement
- **Assignee:** backend

---

## Cartão 2 — Backend: CRUD de Equipamentos

- **Descrição:** Implementar endpoints CRUD para equipamentos:
  - `POST /api/equipments` — criar equipamento
  - `GET /api/equipments/{id}` — obter por id
  - `PUT /api/equipments/{id}` — atualizar
  - `DELETE /api/equipments/{id}` — deletar
  Validar campos obrigatórios e relações (ex.: `ManufacturerId`). Retornar códigos HTTP apropriados.
- **Critérios de aceite:**
  - `POST` valida campos, retorna `201 Created` com `Location` para o recurso criado.
  - `GET/PUT/DELETE` retornam `404` quando não existe.
  - Atualização preserva integridade referencial com `Manufacturer`.
- **Labels:** backend, api, story
- **Assignee:** backend

---

## Cartão 3 — Frontend: Remover `mockEquipments` e integrar com API real

- **Descrição:** Substituir mocks na página de Equipamentos (ex.: `src/pages/admin/Equipamentos.tsx`) por chamadas reais ao endpoint de listagem implementado. Ajustar comportamento de paginação, filtros e ordenação para usar parâmetros da API.
- **Critérios de aceite:**
  - Página exibe dados reais do backend ao navegar entre páginas.
  - Filtros (texto, status, fabricante) e ordenação atualizam a listagem corretamente.
  - Não há dependência de `mockEquipments` após a integração.
- **Labels:** frontend, integração, bug
- **Assignee:** frontend

---

## Cartão 4 — Backend: Endpoint `GET /api/manufacturers` (lista + busca)

- **Descrição:** Expor endpoint para listar fabricantes usado por selects/filters no frontend. Suportar parâmetro `q` para busca por nome.
- **Critérios de aceite:**
  - Retorna lista paginada ou completa (dependendo do design) com `id` e `name`.
  - `q` filtra por nome (case-insensitive).
  - Endpoint documentado no Swagger.
- **Labels:** backend, api
- **Assignee:** backend

---

## Cartão 5 — Backend: Testes unitários para Auth (Login/Refresh)

- **Descrição:** Criar testes unitários para `LoginCommandHandler` e `RefreshTokenCommandHandler`. Cobrir cenários de sucesso, credenciais inválidas, refresh token expirado/revogado e rotação de tokens.
- **Critérios de aceite:**
  - Testes cobrem os caminhos críticos (sucesso/erro) e passam localmente.
  - Utilizar doubles/mocks para `AuthService` e `TokenService` onde necessário.
  - Incluir instruções curtas para executar os testes.
- **Labels:** tests, backend
- **Assignee:** backend

---

## Cartão 6 — Docs: Documentar endpoints de Equipamentos no Swagger/OpenAPI

- **Descrição:** Adicionar anotações e exemplos para os novos endpoints (`GET /api/equipments`, CRUD) e garantir que o Swagger UI mostre schemas e exemplos úteis.
- **Critérios de aceite:**
  - Endpoints aparecem no Swagger com parâmetros, códigos de resposta e exemplos.
  - É possível testar a listagem via Swagger UI.
- **Labels:** docs, api
- **Assignee:** backend

---

### Observação rápida
As implementações de autenticação, refresh token, models e migrations já existem no repositório — esses cards focam na integração dos dados reais (equipamentos/manufacturers) com o frontend e infraestrutura de API.
