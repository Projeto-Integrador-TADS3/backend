Entendido! Com a adição do **Front-end em Next.js**, a arquitetura fica ainda mais robusta e interessante para o projeto. Agora temos uma separação clara de papéis:

1.  **Next.js (Web):** Provavelmente o painel administrativo (onde é mais fácil cadastrar equipamentos, ver relatórios e gerenciar usuários).
2.  **Expo (Mobile):** A ferramenta de campo do engenheiro/comercial (consulta rápida, criar propostas na rua, atualizar status).
3.  **Backend (API):** O cérebro que serve os dois.

Com 4 integrantes, isso se encaixa perfeitamente.

Aqui está o documento atualizado para você enviar ao grupo:

---

# 📄 Documento de Planejamento - Projeto EASY (MVP)

## 1. O que é o Sistema EASY?

### Visão do Negócio
O **EASY** é uma solução de gestão de propostas comerciais para empresas de engenharia (calibração e ensaios). O objetivo é centralizar o conhecimento técnico e agilizar o processo de vendas. Ele substitui planilhas dispersas por uma plataforma integrada onde o comercial consegue montar propostas técnicas com "carrinho de compras", puxando dados já preenchidos pela engenharia.

### Arquitetura da Solução
O sistema será **Multi-plataforma**:
*   **🖥️ Web (Next.js):** Foco na **Administração e Cadastro**. Interface mais rica para digitação de dados complexos (Equipamentos, Serviços, Relatórios) e gestão de usuários.
*   **📱 Mobile (Expo):** Foco na **Mobilidade e Operação**. Para o engenheiro/comercial usar em campo: consultar propostas, criar pedidos rápidos e atualizar status.
*   **⚙️ API (Backend):** Banco de dados e regras de negócio únicas servindo ambos os fronts.

### Funcionamento (Fluxo Principal)
1.  **Admin (Web):** Cadastra Engenheiros, Clientes e o Catálogo de Serviços (Preço/Prazo).
2.  **Comercial (Web/Mobile):** Abre uma "Nova Proposta", seleciona o Cliente.
3.  **Montagem:** Adiciona os serviços desejados. O sistema calcula o Total.
4.  **Gestão:** A proposta é salva e seu status (Aprovada/Reprovada) é atualizado em tempo real, visível tanto no Web quanto no Mobile.

---

## 2. Planejamento das Sprints (Março - Junho)

**Dica de Time (4 Integrantes):**
*   **Dev 1:** Backend & Infra (API/Banco).
*   **Dev 2:** Frontend Web (Next.js) - Foco em Cadastros.
*   **Dev 3:** Frontend Web (Next.js) - Foco em Propostas & Dashboards.
*   **Dev 4:** Mobile (Expo) - Foco em Consumo da API e Visualização.
*(Obs: O Dev 1 e 4 podem colaborar na integração).*

---

### 🏁 Sprint 1: Fundação e Identidade (Semana 1 a 3)
**Objetivo:** API no ar, Login funcionando nas duas plataformas e modelos básicos.

*   **User Stories:**
    *   **US01 - Login:** Acessar o sistema de forma segura.
    *   **US02 - Cadastro de Usuário:** Permitir novos membros na equipe.

*   **Cards de Tarefas:**
    *   **[Backend]** Configurar Servidor/DB. Criar tabela `Users`. Endpoints de Login (JWT).
    *   **[Web Next.js]** Tela de Login. Layout base (Sidebar/Header). Tela de Cadastro de Usuário.
    *   **[Mobile Expo]** Tela de Login. Navegação (Stack/Drawer). Armazenar Token.

---

### 🏁 Sprint 2: Catálogo Técnico (Semana 4 a 7)
**Objetivo:** Permitir que a equipe técnica cadastre o que a empresa vende.
*Estratégia: Foco no Web para cadastros pesados; Mobile foca em consulta.*

*   **User Stories:**
    *   **US03 - Cadastro de Equipamentos:** Cadastrar máquinas e dispositivos.
    *   **US04 - Cadastro de Serviços:** Vincular serviços (Calibração/Ensaio) aos equipamentos com preço e prazo.

*   **Cards de Tarefas:**
    *   **[Backend]** Models `Equipment` e `Service`. Endpoints CRUD completos.
    *   **[Web Next.js]** Telas de formulário de Equipamentos e Serviços (Input complexos, máscaras, tabelas).
    *   **[Mobile Expo]** Tela de lista de serviços (catálogo) para consulta em campo.

---

### 🏁 Sprint 3: Clientes e Fornecedores (Semana 8 a 11)
**Objetivo:** Popular a base de contatos.

*   **User Stories:**
    *   **US05 - Cadastro de Clientes:** Gerenciar dados dos clientes (Nome, CNPJ, Contato).

*   **Cards de Tarefas:**
    *   **[Backend]** Model `Client`. Endpoints CRUD.
    *   **[Web Next.js]** Tela de Cadastro de Clientes (CRUD completo).
    *   **[Mobile Expo]** Tela de detalhes do cliente (visualização).

---

### 🏁 Sprint 4: O Coração do Sistema - Propostas (Semana 12 a 15)
**Objetivo:** Fluxo completo de criação e acompanhamento de propostas.

*   **User Stories:**
    *   **US06 - Criação de Proposta:** Montar a proposta selecionando cliente e serviços.
    *   **US07 - Cálculo Automático:** Somar valores totais.
    *   **US08 - Status da Proposta:** Aprovar ou Reprovar.

*   **Cards de Tarefas:**
    *   **[Backend]** Models `Proposal` e `ProposalItems`. Lógica de soma e salvamento. Endpoint de mudança de status.
    *   **[Web Next.js]** Tela "Montar Proposta" (Seletores, Checkboxes). Tela de Dashboard (Lista de propostas).
    *   **[Mobile Expo]** Tela de detalhes da proposta. Botões rápidos "Aprovar/Reprovar". Lista de minhas propostas.

---

## 3. Diagrama de Banco de Dados (Sugerido)

Como a arquitetura é separada (Web/Mobile/Backend), o banco de dados é o ponto de verdade. O modelo abaixo é robusto o suficiente para o MVP, garantindo integridade dos dados.

### Modelo Entidade-Relacionamento

**1. USERS (Usuários)**
*   `id` (PK)
*   `name`
*   `email` (Único)
*   `password_hash`
*   `role` ('admin', 'comercial', 'engenheiro')

**2. CLIENTS (Clientes)**
*   `id` (PK)
*   `name`
*   `cnpj` (Único)
*   `email`
*   `phone`
*   `address`

**3. EQUIPMENTS (Equipamentos)**
*   `id` (PK)
*   `name`
*   `manufacturer`
*   `model`

**4. SERVICES (Serviços)**
*   `id` (PK)
*   `equipment_id` (FK)
*   `description`
*   `price` (Decimal)
*   `deadline_days`
*   `type` ('Interno', 'Externo')

**5. PROPOSALS (Propostas)**
*   `id` (PK)
*   `client_id` (FK)
*   `user_id` (FK) - *Quem criou*
*   `status` ('Emitida', 'Aprovada', 'Reprovada')
*   `total_price` (Decimal)
*   `created_at`

**6. PROPOSAL_SERVICES (Itens da Proposta)**
*   `id` (PK)
*   `proposal_id` (FK)
*   `service_id` (FK)
*   `price_at_time` (Decimal) - *Captura o preço histórico*

---

### Diagrama Visual (Mermaid)

```mermaid
erDiagram
    USERS ||--o{ PROPOSALS : "cria"
    CLIENTS ||--o{ PROPOSALS : "recebe"
    EQUIPMENTS ||--o{ SERVICES : "possui"
    SERVICES ||--o{ PROPOSAL_SERVICES : "é item de"
    PROPOSALS ||--o{ PROPOSAL_SERVICES : "contém"

    USERS {
        int id PK
        string name
        string email
        string password_hash
        string role
    }

    CLIENTS {
        int id PK
        string name
        string cnpj
        string phone
    }

    EQUIPMENTS {
        int id PK
        string name
        string manufacturer
    }

    SERVICES {
        int id PK
        int equipment_id FK
        string description
        float price
        int deadline_days
    }

    PROPOSALS {
        int id PK
        int client_id FK
        int user_id FK
        string status
        float total_price
    }

    PROPOSAL_SERVICES {
        int id PK
        int proposal_id FK
        int service_id FK
        float price_at_time
    }
```

---

### Resumo Técnico para o Grupo

*   **Backend:** Pode ser Node.js (Express ou NestJS) ou C# (.NET). Recomendo Node.js pela facilidade de integração com o Front e Mobile (mesma linguagem base).
*   **Web (Next.js):** Usar *Server Side Rendering* para as listagens de propostas (melhor performance) e *Client Components* para os formulários dinâmicos.
*   **Mobile (Expo):** Focar em usabilidade. Telas simples, botões grandes para ações em campo.
*   **Banco:** PostgreSQL ou MySQL.

---

## 4. Infraestrutura AWS

O sistema será hospedado na **Amazon Web Services (AWS)** para garantir escalabilidade, segurança e alta disponibilidade.

### Serviços AWS Utilizados

| Serviço | Finalidade |
|---------|-----------|
| **EC2** | Hospedagem da API (Backend) |
| **RDS** | Banco de dados gerenciado (PostgreSQL/MySQL) |
| **S3** | Armazenamento de imagens (equipamentos, clientes) |

### 🏁 Sprint 5: Deploy e Infraestrutura AWS (Semana 16 a 18)

**Objetivo:** Publicar o sistema na AWS e configurar infraestrutura de produção.

*   **User Stories:**
    *   **US09 - Deploy em Produção:** Sistema acessível na internet.
    *   **US10 - Backup e Monitoramento:** Garantir disponibilidade e segurança.

*   **Cards de Tarefas:**
    *   **[Infra]** Criar conta AWS. Configurar EC2 para API.
    *   **[Infra]** Configurar RDS (PostgreSQL/MySQL).
    *   **[Infra]** Configurar S3 para armazenamento de imagens.
    *   **[Backend]** Deploy da API no EC2. Configurar variáveis de ambiente.
    *   **[Web Next.js]** Deploy (Vercel/Netlify ou EC2). Apontar para API EC2.
    *   **[Mobile Expo]** Build e publicação na Play Store / App Store (ou EAS Publish).

### Checklist AWS de Produção

- [ ] Criar instância EC2 (t3.micro ou t3.small)
- [ ] Criar banco RDS (PostgreSQL/MySQL)
- [ ] Criar bucket S3 para imagens
- [ ] Configurar Security Groups (firewall)
- [ ] Configurar SSL/TLS (HTTPS)
- [ ] Configurar domínio (opcional)

Este planejamento está alinhado com o prazo de faculdade e divide bem o trabalho entre os 4 membros!