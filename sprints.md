# Planejamento das Sprints - Projeto EASY

## Estrutura do Time (4 Integrantes)

| Dev | Foco |
|-----|------|
| Dev 1 | Backend & Infra (API/Banco) |
| Dev 2 | Frontend Web (Next.js) - Cadastros |
| Dev 3 | Frontend Web (Next.js) - Propostas & Dashboards |
| Dev 4 | Mobile (Expo) - Consumo da API e Visualização |

---

## Sprint 1: Fundação e Identidade (Semana 1 a 3)

**Objetivo:** API no ar, Login funcionando nas duas plataformas e modelos básicos.

### User Stories
| US | Descrição |
|----|-----------|
| US01 | Login: Acessar o sistema de forma segura |
| US02 | Cadastro de Usuário: Permitir novos membros na equipe |

### Cards de Tarefas

| Responsável | Tarefa |
|-------------|--------|
| **Backend** | Configurar Servidor/DB. Criar tabela `Users`. Endpoints de Login (JWT). |
| **Web Next.js** | Tela de Login. Layout base (Sidebar/Header). Tela de Cadastro de Usuário. |
| **Mobile Expo** | Tela de Login. Navegação (Stack/Drawer). Armazenar Token. |

---

## Sprint 2: Catálogo Técnico (Semana 4 a 7)

**Objetivo:** Permitir que a equipe técnica cadastre o que a empresa vende.

> Estratégia: Foco no Web para cadastros pesados; Mobile foca em consulta.

### User Stories
| US | Descrição |
|----|-----------|
| US03 | Cadastro de Equipamentos: Cadastrar máquinas e dispositivos |
| US04 | Cadastro de Serviços: Vincular serviços aos equipamentos com preço e prazo |

### Cards de Tarefas

| Responsável | Tarefa |
|-------------|--------|
| **Backend** | Models `Equipment` e `Service`. Endpoints CRUD completos. |
| **Web Next.js** | Telas de formulário de Equipamentos e Serviços (Input complexos, máscaras, tabelas). |
| **Mobile Expo** | Tela de lista de serviços (catálogo) para consulta em campo. |

---

## Sprint 3: Clientes e Fornecedores (Semana 8 a 11)

**Objetivo:** Popular a base de contatos.

### User Stories
| US | Descrição |
|----|-----------|
| US05 | Cadastro de Clientes: Gerenciar dados dos clientes (Nome, CNPJ, Contato) |

### Cards de Tarefas

| Responsável | Tarefa |
|-------------|--------|
| **Backend** | Model `Client`. Endpoints CRUD. |
| **Web Next.js** | Tela de Cadastro de Clientes (CRUD completo). |
| **Mobile Expo** | Tela de detalhes do cliente (visualização). |

---

## Sprint 4: O Coração do Sistema - Propostas (Semana 12 a 15)

**Objetivo:** Fluxo completo de criação e acompanhamento de propostas.

### User Stories
| US | Descrição |
|----|-----------|
| US06 | Criação de Proposta: Montar a proposta selecionando cliente e serviços |
| US07 | Cálculo Automático: Somar valores totais |
| US08 | Status da Proposta: Aprovar ou Reprovar |

### Cards de Tarefas

| Responsável | Tarefa |
|-------------|--------|
| **Backend** | Models `Proposal` e `ProposalItems`. Lógica de soma e salvamento. Endpoint de mudança de status. |
| **Web Next.js** | Tela "Montar Proposta" (Seletores, Checkboxes). Tela de Dashboard (Lista de propostas). |
| **Mobile Expo** | Tela de detalhes da proposta. Botões rápidos "Aprovar/Reprovar". Lista de minhas propostas. |

---

## Cronograma Resumido

| Sprint | Período | Entregável Principal |
|--------|---------|---------------------|
| Sprint 1 | Semana 1-3 | Autenticação e Base |
| Sprint 2 | Semana 4-7 | Catálogo de Serviços |
| Sprint 3 | Semana 8-11 | Gestão de Clientes |
| Sprint 4 | Semana 12-15 | Sistema de Propostas |
| Sprint 5 | Semana 16-18 | Deploy na AWS |

---

## Sprint 5: Deploy e Infraestrutura AWS (Semana 16 a 18)

**Objetivo:** Publicar o sistema na AWS e configurar infraestrutura de produção.

### User Stories
| US | Descrição |
|----|-----------|
| US09 | Deploy em Produção: Sistema acessível na internet |
| US10 | Backup e Monitoramento: Garantir disponibilidade e segurança |

### Cards de Tarefas

| Responsável | Tarefa |
|-------------|--------|
| **Infra** | Criar conta AWS. Configurar EC2 para API. |
| **Infra** | Configurar RDS (PostgreSQL/MySQL). |
| **Infra** | Configurar S3 para armazenamento de imagens. |
| **Backend** | Deploy da API no EC2. Configurar variáveis de ambiente. |
| **Web Next.js** | Deploy (Vercel/Netlify ou EC2). Apontar para API EC2. |
| **Mobile Expo** | Build e publicação na Play Store / App Store (ou EAS Publish). |

### Checklist AWS

- [ ] Criar instância EC2 (t3.micro ou t3.small)
- [ ] Criar banco RDS (PostgreSQL/MySQL)
- [ ] Criar bucket S3 para imagens
- [ ] Configurar Security Groups (firewall)
- [ ] Configurar SSL/TLS (HTTPS)
- [ ] Configurar domínio (opcional)