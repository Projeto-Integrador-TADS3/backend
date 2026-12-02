# EASY — API

API do **EASY**, sistema de gestão comercial e técnica de propostas para laboratórios de calibração e ensaios. Atende o front-end web e o aplicativo móvel dos engenheiros.

## Sumário

- [Tecnologias](#tecnologias)
- [Como executar](#como-executar)
- [Primeiro acesso](#primeiro-acesso)
- [Dados de demonstração](#dados-de-demonstração)
- [Configuração](#configuração)
- [Perfis e regras de acesso](#perfis-e-regras-de-acesso)
- [Funcionalidades principais](#funcionalidades-principais)
- [Documentação dos endpoints](#documentação-dos-endpoints)
- [Testes](#testes)
- [Estrutura do projeto](#estrutura-do-projeto)

## Tecnologias

| Área | Tecnologia |
| --- | --- |
| Base | .NET 8, ASP.NET Core |
| Dados | Entity Framework Core 8, MySQL 8 (Pomelo) |
| Autenticação | JWT com refresh token, senhas com BCrypt |
| Tempo real | SignalR |
| Arquivos | Amazon S3 (fotos de equipamentos) |

## Como executar

Pré-requisitos: Docker e Docker Compose.

```bash
docker compose up --build -d          # sobe MySQL, API, front-end e túnel
docker compose logs api --tail 200    # acompanha os logs da API
docker compose down                   # encerra os serviços
```

A API responde em `http://localhost:5000`. As migrations do banco são aplicadas automaticamente na inicialização, inclusive sobre bancos com dados de versões anteriores.

Para conferir o banco:

```bash
docker exec -i backend_tads3_mysql mysql -u tads3user -ptads3password -D backend_tads3 -e "SHOW TABLES;"
```

## Primeiro acesso

Toda a API exige autenticação, com exceção do login, da renovação de token, do health check e do link público de proposta. **Somente um Admin cadastra usuários.** Com o banco vazio, o cadastro sem login é liberado uma única vez para criar o Admin inicial:

```bash
# 1. Criar o Admin inicial (só funciona com o banco sem usuários)
curl -s -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"name":"Administrador","email":"admin@empresa.com.br","cpf":"12345678901","password":"SenhaForte123!","confirmPassword":"SenhaForte123!","role":"Admin"}'

# 2. Fazer login
curl -s -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@empresa.com.br","password":"SenhaForte123!"}'

# 3. Cadastrar os demais usuários: mesmo /api/auth/register,
#    com o cabeçalho "Authorization: Bearer <token do Admin>"
```

## Dados de demonstração

Para apresentações e testes manuais, há um conjunto de dados de exemplo: fabricantes com seus modelos, catálogo de tecnologias, equipamentos de ensaio e calibração (alguns acreditados) com mais de uma tecnologia, serviços com horas, clientes com contatos e condição de pagamento, um laboratório, dois organismos certificadores, o modelo da proposta (dados da empresa e responsáveis técnicos) e 15 propostas em status, etapas e meses variados. As propostas vêm no formato atual: valor interno e subcontratado, desconto, valor final, forma de pagamento, idioma, entregáveis (com o Selo Anatel automático nas propostas com equipamento acreditado), organismo e uma revisão (Rev.01 substituindo a Rev.00). O modelo da proposta só é criado se ainda não existir, então nunca sobrescreve o que o Admin configurou. A bateria `seed` dos testes ponta a ponta confere essas regras.

1. Inicie a API ao menos uma vez, para criar as tabelas.
2. Crie o Admin inicial (veja [Primeiro acesso](#primeiro-acesso)). As propostas de exemplo ficam em nome dele.
3. Execute o carregamento:

```bash
./scripts/run-seed.sh             # Linux/macOS
./scripts/run-seed.sh --volume    # inclui 250 propostas extras para testar filtros e painéis
```

```powershell
.\scripts\run-seed.ps1            # Windows
.\scripts\run-seed.ps1 -Volume
```

Use um banco sem propostas reais: os exemplos ocupam os códigos 0001 a 0014 do ano, e o carregamento recusa o banco que já tem esses códigos. O carregamento pode ser repetido: ele substitui apenas os próprios registros de exemplo. Ao final, a API é reiniciada para gerar o histórico inicial de versões dos cadastros. As propostas de volume usam códigos com o sufixo `-carga`, para não consumir a numeração real.

## Configuração

As chaves podem ser definidas no `appsettings.json` ou por variáveis de ambiente, usando `__` como separador.

| Variável | Descrição |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | Conexão com o MySQL. |
| `JwtSettings__SecretKey` | Segredo de assinatura dos tokens. Também protege os links de proposta enviados aos clientes. **Use um valor próprio e forte em produção.** |
| `JwtSettings__Issuer`, `JwtSettings__Audience` | Emissor e público dos tokens. |
| `Cors__AllowedOrigins` | Domínios do front-end separados por `;` (ex.: `https://easy.empresa.com.br`). Sem valor, aceita qualquer origem. A API não usa cookies, então não há envio de credenciais. |
| `Storage__Provider` | Onde ficam as fotos: `S3` (padrão, produção) ou `Local` (disco, sem AWS; padrão do `docker-compose.yml` de desenvolvimento). Qualquer outro valor impede a API de iniciar. |
| `Storage__LocalPath`, `Storage__PublicBaseUrl`, `Storage__SignedUrlExpiryMinutes` | Só para `Local`: pasta dos arquivos, endereço público da API nas URLs (vazio usa o da requisição) e validade das URLs assinadas (60 min). |
| `Aws__BucketName`, `Aws__Region` | Bucket e região do S3 para fotos (provedor `S3`). Credenciais seguem a cadeia padrão da AWS (veja `.env.example` e `scripts/README.md`). |

## Perfis e regras de acesso

| Perfil | Vê valores | Permissões |
| --- | --- | --- |
| **Admin** | Sim | Acesso completo, incluindo usuários, auditoria e desempenho da equipe. |
| **Comercial** | Sim | Clientes, contatos e propostas: criar, revisar, aprovar, reprovar e gerar link para o cliente. Painel comercial. No catálogo técnico (equipamentos, serviços, fabricantes, laboratórios e organismos) **só visualiza**, e no serviço altera apenas a seção de preço. |
| **Engenheiro** | **Não** | Catálogo técnico (equipamentos, serviços, fabricantes, laboratórios e organismos), etapa de execução das propostas e painel de engenharia. |

Regras transversais:

- **Valores monetários:** todo campo de valor nos DTOs é marcado com `[Money]` e omitido da resposta para quem não é Comercial ou Admin (`Utils/MoneySerialization.cs`). A API não inicia se algum DTO tiver um campo com nome de valor (`Price`, `Value`, `Revenue`…) sem classificação explícita, o que impede vazamentos por esquecimento. Os controllers também anulam esses valores antes de montar a resposta (`PriceRedaction`), como segunda camada de proteção. A única exceção são os DTOs marcados com `[ClientFacing]`, usados no link público, em que o cliente vê os valores da própria proposta.
- **Erros:** violação de regra de negócio retorna `400`; gravações simultâneas conflitantes, como duas revisões da mesma proposta, retornam `409`; falhas inesperadas retornam `500` sem detalhes internos. O corpo é sempre `{ "message": "..." }` (`Utils/ApiExceptionHandler.cs`); em dados inválidos, vem também `errors` com as mensagens por campo. No Swagger, esse formato aparece como `ApiErrorDto`.
- **Cadastros técnicos:** equipamento, serviço, fabricante, laboratório e organismo são mantidos pelo Engenheiro e pelo Admin (`Utils/CatalogRoles.cs`). O Comercial recebe `403` ao criar, editar ou excluir; no `PUT /api/services/{id}` ele altera só a seção de preço (preço financeiro, comercial, peso e valor/hora), e os demais campos enviados são ignorados.
- **Serviço Externo:** só o Engenheiro cadastra (`POST /api/services` com `type: 2` por Admin retorna `403`). Serviço Interno é cadastrado pelo Engenheiro ou pelo Admin. O Engenheiro não define preço: o Comercial precifica depois.
- **Datas:** gravadas e retornadas em UTC (sufixo `Z`). Filtros e agrupamentos por dia ou mês seguem o horário de Brasília.

## Funcionalidades principais

- **Fotos de equipamento sem depender da AWS:** com `Storage__Provider=Local` as fotos vão para uma pasta do servidor e são entregues por `GET /api/files/{chave}` com URL assinada e com prazo (HMAC com o segredo do JWT), no mesmo formato das URLs pré-assinadas do S3. A rota só responde nesse modo, recusa assinatura inválida ou vencida (403) e nunca sai da pasta de armazenamento. Em produção use `S3`.
- **Propostas congeladas:** cada proposta guarda uma cópia completa do cliente, contato, equipamentos, tecnologias, serviços, horas e preços no momento da emissão. Alterações posteriores no cadastro não afetam propostas existentes.
- **Itens com quantidades:** cada item combina um equipamento, uma tecnologia, a quantidade de equipamentos, a quantidade de amostras e um ou mais serviços daquela tecnologia. O subtotal é a soma dos serviços multiplicada pela quantidade de equipamentos.
- **Revisões:** editar uma proposta cria uma nova revisão (Rev.00, Rev.01…). A anterior permanece congelada e é marcada como substituída.
- **Uma pessoa edita por vez:** quem abre a edição de uma proposta recebe uma trava renovada automaticamente (`POST/DELETE /api/proposals/{id}/lock`), que vence em 2 minutos sem renovação (`ProposalLocks:LeaseSeconds`). Enquanto ela estiver ativa, os demais veem quem está editando e não conseguem revisar, aprovar, reprovar, mudar a etapa, excluir nem aceitar pelo link. Só um Admin pode assumir a edição de outra pessoa.
- **Fluxo do serviço (Engenheiro):** o serviço não tem descrição nem requisito; ele é identificado por *tipo do equipamento · tecnologia · equipamento* (`label` no DTO) e guarda as horas de engenheiro e de técnico (antes na análise crítica, que deixou de existir). No cadastro, `POST/PUT /api/services` aceitam o equipamento escolhido (`equipmentId`) e, em `equipment`, os campos do equipamento como estão no formulário: se algum for diferente, é criada uma **nova instância do equipamento** (com `sourceEquipmentId` apontando para a original, que não muda) e ela passa a ser a do serviço. A tecnologia do serviço precisa ser uma das tecnologias do equipamento.
- **Equipamento:** tipo sempre Ensaio (`1`) ou Calibração (`2`) e campo `isAccredited`. O escopo é por tecnologia (não há mais escopo geral). O modelo pertence ao fabricante: `GET /api/manufacturers/{id}/models?search=` sugere os existentes e, ao salvar, um modelo digitado que não existe é criado. `GET /api/equipment?search=` busca por nome, modelo ou fabricante.
- **Catálogo de tecnologias:** toda tecnologia digitada é salva (`GET/POST /api/equipment/technologies`) e fica disponível para seleção.
- **Selo Anatel:** vem do equipamento. Proposta com equipamento acreditado recebe automaticamente o selo, o modelo de texto pré-preenchido (`natel` no DTO da proposta) e o entregável *Selo Anatel*; sem equipamento acreditado, o entregável é retirado. Itens acreditados e não acreditados podem estar na mesma proposta. `GET /api/services/natel-preview?serviceIds=...` mostra o selo antes de salvar. Não há selo Inmetro.
- **Analytics:** `GET /api/analytics/proposals-by-status`, `revenue-by-period?period=day|week|month`, `top-clients`, `top-services` e `average-deal-time`, com cache de 5 minutos invalidado a cada mudança de proposta.
- **Linha do tempo:** criação, revisões e mudanças de status e de etapa ficam registradas com autor e data.
- **Documento da proposta (PDF):** `GET /api/proposals/{id}/document` devolve o conteúdo congelado da proposta e o modelo de texto (empresa, logo, abertura, cláusulas, fechamento e responsáveis técnicos). `POST /api/proposals/{id}/document/generate` congela o modelo na proposta, registra o evento `DocumentGenerated` na linha do tempo e, com `{"refresh": true}`, troca o texto congelado pelo atual e descarta os ajustes do comercial (só na revisão atual ainda emitida e com a edição da proposta aberta). Só Comercial e Admin acessam (o documento tem valores). O cliente baixa o mesmo documento pelo link, em `GET /api/public/proposals/{token}/document`, que só responde com o documento já congelado; o download dele fica registrado na linha do tempo (`POST .../document/downloaded`, no máximo um evento a cada 10 minutos).
- **Modelo da proposta (Admin):** `GET/PUT /api/proposal-document-settings`. As condições gerais são uma lista de cláusulas (`id` estável, título, texto, obrigatória, ligada por padrão); os textos aceitam campos como `{cliente}` e `{validade}`, e campo inexistente é recusado. Os entregáveis são 1 Certificado de calibração, 2 Certificado de ensaio, 3 Selo Anatel, 4 Certificado Anatel e 5 Selo Inmetro, independentes entre si; o Selo e o Certificado Anatel (3 e 4) fazem o aviso da homologação Anatel entrar no documento, e o Selo Inmetro (5) nunca. A logo (PNG ou JPG, até 256 KB, conferida pelo conteúdo do arquivo) é enviada em `PUT /api/proposal-document-settings/logo` e guardada uma única vez por conteúdo (`DocumentLogos`); o modelo e as propostas congeladas guardam só o hash. A imagem do selo Anatel segue o mesmo caminho e as mesmas regras (`PUT/DELETE /api/proposal-document-settings/seal`, com `version`, e 409 se a versão estiver velha); ela aparece ao lado do entregável "Selo Anatel" só nas propostas que o incluem (para as demais, a API não envia a imagem). A imagem do selo Inmetro segue o mesmo caminho (`PUT/DELETE /api/proposal-document-settings/inmetro-seal`, mesmas regras, versão e 409; os erros falam em "selo do Inmetro") e aparece ao lado do entregável "Selo Inmetro" só nas propostas que o incluem (o modelo expõe `inmetroSealDataUrl`; o documento congelado guarda `inmetroSealSha256`, só o hash). `sealImageOnly` no `PUT /api/proposal-document-settings` é uma opção só, que vale para os dois selos (o nome foi mantido por compatibilidade): mostra só a imagem dos selos, sem o texto do selo nem o aviso da homologação Anatel; sem nenhuma imagem de selo enviada a API responde 400 ("Envie a imagem do selo Anatel ou do selo Inmetro antes de mostrar só a imagem."), e remover a última imagem de selo desliga a opção. Documentos já congelados antes do selo existir abrem normalmente, sem imagem; "Usar textos atuais" traz também o selo atual, e trocar o selo ou a opção conta como mudança do modelo (`templateChangedSinceFrozen`). O salvamento exige a versão que a tela carregou (`version`); se outra pessoa salvou antes, a API responde 409.
- **Histórico do modelo:** cada gravação cria uma versão (mesmo mecanismo de versões dos cadastros). `GET /api/proposal-document-settings/versions` lista quem mudou e quando, e `POST /api/proposal-document-settings/restore` traz uma versão antiga como versão nova, sem apagar nada. A logo e os selos entram no histórico só pelo hash (mais a opção "só a imagem") e as imagens não são restauradas: a opção volta junto da versão só se o modelo atual ainda tem imagem de algum selo.
- **Ajuste por proposta (Comercial e Admin):** `PUT/DELETE /api/proposals/{id}/document/content` liga, desliga, edita, reordena e cria cláusulas, e edita abertura, aviso Anatel e fechamento só naquela proposta, sem alterar o modelo. A marca "obrigatória" do modelo só avisa na tela: Comercial e Admin podem desligar, alterar e tirar qualquer cláusula, só naquela proposta. Só na revisão atual ainda emitida e com o link ainda não enviado ao cliente (depois do link, o texto só muda com uma revisão nova), e só quem está com a edição da proposta aberta (`POST /api/proposals/{id}/lock`) consegue gravar; com outra pessoa editando, a API responde 409 (um Admin pode assumir a edição). As revisões herdam o modelo congelado e os ajustes. Os mesmos ajustes também podem ir junto da criação (`POST /api/proposals`) e da revisão (`POST /api/proposals/{id}/revisions`) no campo opcional `documentOverride`, com o mesmo formato e as mesmas validações de `PUT .../document/content`, gravados na mesma transação da proposta (ajuste inválido responde 400 e nada é criado; só um ajuste real registra o evento `DocumentEdited`). Campo ausente: a criação sai sem ajuste e a revisão herda o da revisão atual; campo presente substitui o herdado, e objeto vazio ou igual ao modelo deixa a proposta sem ajuste. Na revisão com o mesmo idioma o ajuste vale contra o modelo congelado herdado; com idioma novo, contra o modelo atual da empresa naquele idioma. Para o formulário mostrar o modelo ao Comercial (que não acessa `proposal-document-settings`), `GET /api/proposal-document-template` (Comercial e Admin) devolve a empresa, os textos e cláusulas nos dois idiomas, os responsáveis e os campos permitidos, sem imagens.
- **Aceite pelo cliente:** `POST /api/proposals/{id}/share-link` gera um link assinado, válido por 30 dias. Com ele, o cliente consulta e responde a proposta sem login, sem ver a composição interna de custos.
- **Versionamento de cadastros:** equipamentos, serviços, clientes, fabricantes e organismos guardam número de versão e uma cópia de cada versão com autor e data (`GET /api/versions`).
- **Painéis por perfil:** painel comercial (funil, conversão, valores, clientes e follow-ups) e painel de engenharia (fila de execução, prazos, atrasos e horas), sem nenhum valor no painel de engenharia.
- **Listagem gerencial:** filtros, ordenação, paginação, totais e exportação em CSV compatível com o Excel em português.
- **Tempo real:** o hub SignalR `/hubs/proposals` notifica toda criação, revisão e mudança de status ou de etapa. As notificações não incluem valores.

## Documentação dos endpoints

Com a API em ambiente de desenvolvimento (`ASPNETCORE_ENVIRONMENT=Development`), a documentação interativa fica em `http://localhost:5000/swagger`. Ela lista todos os endpoints, parâmetros e modelos de resposta e permite testar chamadas autenticadas pelo botão **Authorize**.

## Testes

Testes unitários (regras de domínio, controllers com banco em memória e agregações de analytics):

```bash
dotnet test backend-tads3.Tests
```

Os testes ponta a ponta sobem um MySQL e a API em contêineres descartáveis e validam o comportamento real contra o banco:

```bash
./tests/e2e/run.sh              # todas as baterias
./tests/e2e/run.sh seguranca    # apenas uma: legado | paineis | seguranca | trava | planilha | documento
```

| Bateria | O que cobre |
| --- | --- |
| `legado` | Atualização de um banco com dados no formato antigo, criação de propostas, congelamento, revisões, versionamento e ocultação de valores. |
| `paineis` | Listagem com filtros, paginação e totais, exportação CSV e os painéis comercial e de engenharia. |
| `seguranca` | Cadastro restrito, gestão de usuários, bloqueio sem login, valores por perfil, link do cliente e versionamento de contatos. |
| `trava` | Trava de edição: uma pessoa edita por vez, bloqueios para os demais, renovação, Admin assumindo, expiração e revisões simultâneas. |
| `documento` | Modelo da proposta e documento em PDF: permissões, validações dos textos, congelamento, atualização, selos Anatel e Inmetro (aviso e imagem de cada selo: envio, validação, só a imagem compartilhada, histórico, congelamento, link do cliente, entregável 5 e documentos antigos sem selo), revisões, proposta aprovada e link do cliente. |
| `fotos` | Fotos de equipamento com armazenamento local: envio, URL assinada, assinatura adulterada ou vencida, travessia de pasta, limites, exclusão. |
| `seed` | Seed de demonstração: aplica duas vezes sem duplicar, valores e descontos coerentes, pagamento, revisão, modelo da proposta e documento, seed de volume. |

Requisitos: Docker e Python 3. Os contêineres são removidos ao final.

## Estrutura do projeto

```text
backend/
├── Controllers/        # Endpoints HTTP
├── Data/               # DbContext, configurações do EF Core e migrations
├── DTOs/               # Contratos de entrada e saída
├── Hubs/               # Hub SignalR de propostas
├── Models/             # Entidades de domínio e regras de negócio
├── Queries/            # Filtros e projeções de propostas
├── Services/           # Regras de propostas e painéis, trava de edição, autenticação, notificações, links, CSV
├── Utils/              # Ocultação de valores, tratamento de erros, fuso horário
├── scripts/            # Dados de demonstração e provisionamento do S3
└── tests/e2e/          # Testes ponta a ponta
```
