# Cartões Kanban (Atualizado a partir de planejamento e sprints)

Arquivo gerado automaticamente a partir de `planejamento.md` e `sprints.md`. Copie cada cartão abaixo para criar issues/cards no GitHub Projects.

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

## Sprint 1 — Fundação e Identidade (Semana 1-3)

- **Cartão 7 — Backend: Servidor, DB e autenticação finalização**

- **Descrição:** Verificar e finalizar a configuração do servidor e banco de dados em `AppDbContext`. Garantir endpoints de autenticação (`/api/auth/login`, `/api/auth/register`, `/api/auth/refresh`) prontos para integração com front-end. Provisionar variáveis de ambiente para JWT no ambiente de desenvolvimento.
- **Critérios de aceite:**
  - Endpoints de login/register/refresh testáveis via Swagger/Postman.
  - Configuração de DB (migrations aplicadas) em ambiente de dev.
  - Documentação mínima de como executar em dev (variáveis env necessárias).
- **Labels:** backend, infra
- **Assignee:** backend

- **Cartão 8 — Web: Tela de Login e Layout Base (Next.js)**

- **Descrição:** Criar telas básicas de Login e Registro no Web (Next.js), implementar armazenamento do token e navegação básica (Sidebar/Header).
- **Critérios de aceite:**
  - Login consome `POST /api/auth/login` e salva token no storage.
  - Layout base com sidebar/header disponível para demais telas.
- **Labels:** frontend, web
- **Assignee:** frontend

- **Cartão 9 — Mobile: Login (Expo)**

- **Descrição:** Implementar tela de login no app Expo, armazenar token e configurar navegação (Stack/Drawer).
- **Critérios de aceite:**
  - Login consome `POST /api/auth/login` e mantém sessão.
  - Navegação básica entre telas protegidas por autenticação.
- **Labels:** mobile, expo
- **Assignee:** mobile

---

## Sprint 2 — Catálogo Técnico (Semana 4-7)

- **Cartão 10 — Backend: CRUD Services (Serviços)**

- **Descrição:** Implementar endpoints CRUD para `Service` (vinculado a `Equipment`). Incluir paginação simples para listagem.
- **Critérios de aceite:**
  - Endpoints `GET/POST/PUT/DELETE /api/services` implementados.
  - Validações de payload e integridade com `equipmentId`.
- **Labels:** backend, api
- **Assignee:** backend

- **Cartão 11 — Web: Telas de Equipamentos e Serviços (Forms/Tables)**

- **Descrição:** Implementar formulários e listas para criação/edição/exibição de `Equipments` e `Services` no painel administrativo.
- **Critérios de aceite:**
  - Formulários validados e listagens paginadas.
  - Integração com endpoints CRUD.
- **Labels:** frontend, web
- **Assignee:** frontend

- **Cartão 12 — Mobile: Catálogo de Serviços (consulta)**

- **Descrição:** Tela de lista de serviços para consulta em campo, com filtros básicos.
- **Critérios de aceite:**
  - Lista consumida do endpoint `GET /api/services`.
  - Filtro por equipamento disponível.
- **Labels:** mobile, expo
- **Assignee:** mobile

---

## Sprint 3 — Clientes e Fornecedores (Semana 8-11)

- **Cartão 13 — Backend: CRUD Clients (Clientes)**

- **Descrição:** Implementar model `Client` e endpoints CRUD para gerenciar clientes (nome, cnpj, contato, endereço).
- **Critérios de aceite:**
  - Endpoints `GET/POST/PUT/DELETE /api/clients` prontos.
  - Validações de campos (CNPJ se aplicável) e integridade.
- **Labels:** backend, api
- **Assignee:** backend

- **Cartão 14 — Web: Tela de Cadastro de Clientes**

- **Descrição:** Formulário CRUD de clientes no painel administrativo.
- **Critérios de aceite:**
  - Funcionalidade de criação, edição e listagem de clientes.
  - Integração com backend.
- **Labels:** frontend, web
- **Assignee:** frontend

- **Cartão 15 — Mobile: Visualização de Cliente**

- **Descrição:** Tela móvel para visualizar detalhes do cliente.
- **Critérios de aceite:**
  - Dados do cliente exibidos corretamente via API.
- **Labels:** mobile, expo
- **Assignee:** mobile

---

## Sprint 4 — Propostas (Semana 12-15)

- **Cartão 16 — Backend: Propostas e Itens (Proposal + ProposalServices)**

- **Descrição:** Implementar modelos `Proposal` e `ProposalService` (itens), endpoints para criar proposta, adicionar itens, calcular total e mudar status.
- **Critérios de aceite:**
  - Endpoints `POST /api/proposals`, `GET /api/proposals`, `PUT /api/proposals/{id}/status` implementados.
  - Cálculo do `totalPrice` consistente com `price_at_time` dos itens.
- **Labels:** backend, api, domain
- **Assignee:** backend

- **Cartão 17 — Web: Montar Proposta e Dashboard de Propostas**

- **Descrição:** Tela para montar proposta (seleção de cliente, adicionar serviços), visualizar lista de propostas e estado (Emitida/Aprovada/Reprovada).
- **Critérios de aceite:**
  - Montagem salva no backend e exibe total calculado.
  - Dashboard com filtros por status e busca.
- **Labels:** frontend, web
- **Assignee:** frontend

- **Cartão 18 — Mobile: Minhas Propostas e Ações Rápidas**

- **Descrição:** Tela móvel para listar propostas do usuário e executar ações rápidas (aprovar/reprovar).
- **Critérios de aceite:**
  - Ações alteram o status via API e atualizam UI.
- **Labels:** mobile, expo
- **Assignee:** mobile

---

## Sprint 5 — Deploy e Infra (Semana 16-18)

- **Cartão 19 — Infra: AWS — EC2, RDS e S3**

- **Descrição:** Provisionar infraestrutura na AWS: EC2 para API, RDS para banco e S3 para arquivos. Configurar security groups e backups básicos.
- **Critérios de aceite:**
  - Instância EC2 e RDS criadas e comunicando.
  - Bucket S3 criado para upload de imagens.
- **Labels:** infra, devops
- **Assignee:** infra

- **Cartão 20 — Release: Deploy da API e Web**

- **Descrição:** Fazer deploy da API e do frontend (Vercel/EC2) apontando para variáveis de produção; configurar SSL e domínio se disponível.
- **Critérios de aceite:**
  - Endpoints em produção acessíveis por HTTPS.
  - Monitoramento básico e logs funcionando.
- **Labels:** release, infra
- **Assignee:** infra

---

## Tarefas transversais

- **Cartão 21 — Testes & CI**

- **Descrição:** Configurar pipeline CI para rodar testes unitários e integração mínima. Incluir testes para autenticação e fluxos críticos.
- **Critérios de aceite:**
  - Pipeline executa testes em PRs.
  - Testes essenciais (login, refresh, criação de usuários) passam.
- **Labels:** ci, tests
- **Assignee:** backend

- **Cartão 22 — Docs/Swagger e Guia de Contribuição**

- **Descrição:** Atualizar Swagger/OpenAPI com novos endpoints e criar `CONTRIBUTING.md` com passos para rodar o projeto localmente (migrations, env vars, comandos).
- **Critérios de aceite:**
  - Swagger exibe novos endpoints e exemplos.
  - `CONTRIBUTING.md` descreve como rodar app em dev.
- **Labels:** docs
- **Assignee:** backend

---

### Observação
O arquivo original `KANBAN_CARDS.md` foi criado com foco nos endpoints de Equipamentos. Este arquivo consolidado inclui todos os cartões extraídos de `planejamento.md` e `sprints.md`.
