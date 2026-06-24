# Cultiva

Plataforma de gestão de projetos culturais com inteligência de dados públicos.

---

## Stack

- Backend: ASP.NET Core 8 (C#)
- Frontend: Angular 17+
- Banco de dados: SQL Server / Azure SQL
- Pipelines de dados: Python 3.11+
- Cloud: Microsoft Azure

---

## Como rodar localmente

### Pré-requisitos

- .NET 8 SDK
- SQL Server (local ou Docker)
- Python 3.11+

### Backend
```bash
cd src/backend/Cultiva.API
dotnet restore
dotnet ef database update
dotnet run
```

A API sobe em `http://localhost:5193`.
O Swagger estará disponível em `http://localhost:5193/swagger`.

### Pipeline Salic

```bash
cd pipelines/salic_ingestion
pip install requests pandas
python salic_client.py
```

---

## Decisões de Arquitetura

### BaseEntity

Todas as entidades herdam de `BaseEntity`, que centraliza os campos comuns
a todas as tabelas do sistema. `Id` é um GUID gerado automaticamente na
criação do objeto em memória. `CreatedAt` é preenchido automaticamente na
criação. `UpdatedAt` é preenchido manualmente nas atualizações. `IsActive`
controla o soft delete — registros nunca são deletados fisicamente do banco.

### Soft Delete com Global Query Filters

O `CultivaDbContext` aplica filtros automáticos em todas as queries via
`HasQueryFilter`. Registros com `IsActive = false` nunca aparecem nos
resultados sem necessidade de filtrar manualmente no código. Entidades
filhas como `ProjectDocument`, `ProjectMember` e `ProjectTask` filtram
também pelo `IsActive` do projeto pai, evitando que dados de projetos
inativados apareçam nas listagens.

### Cascade Delete e Quebra de Ciclos

O SQL Server não permite múltiplos caminhos de cascade delete apontando
para a mesma tabela. Todas as relações secundárias com `User` utilizam
`DeleteBehavior.Restrict` para quebrar esses ciclos. Na prática o cascade
nunca é acionado porque a deleção física não ocorre no sistema.

### ProjectTask — Auto-referência

`ProjectTask` suporta hierarquia de subtarefas através de uma relação
consigo mesma via `ParentTaskId`. Uma tarefa pode conter subtarefas
ilimitadas, permitindo decompor atividades complexas de um projeto cultural
em partes menores e atribuíveis.

### Cidade e IndicadorCidade

`Cidade` armazena dados geográficos fixos como nome, UF, código IBGE e
área em km². `IndicadorCidade` armazena dados demográficos e culturais
versionados por ano de referência, permitindo manter o histórico entre
censos e estimativas anuais. Os campos `IndicePotencialCultural` e
`IndiceDeficitCultural` são calculados e atualizados pela camada de IA.

---

## Enums

| Enum | Valores |
|---|---|
| `UserRole` | PlatformAdmin, OrganizationManager, Producer, Collaborator, Viewer |
| `ProjectRole` | Owner, Manager, Collaborator, Viewer |
| `ProjectStatus` | Draft, UnderReview, Approved, InProgress, AccountRendering, Completed, Cancelled |
| `EventType` | Rehearsal, Recording, Presentation, Exhibition, Workshop, Meeting, PressConference, Deadline, Other |
| `CulturalSegment` | Music, Audiovisual, VisualArts, Literature, Heritage, Circus, Dance, Theater, Other |
| `TaskStatus` | Todo, InProgress, Blocked, Done, Cancelled |
| `TaskPriority` | Low, Medium, High, Critical |
| `DocumentType` | WorkPlan, Budget, Contract, AccountRendering, Media, Other |

---

## Variáveis de Ambiente

| Variável | Descrição |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Development`, `Staging` ou `Production` |
| `ConnectionStrings__DefaultConnection` | String de conexão do SQL Server |
| `Cors__AllowedOrigin` | Domínio autorizado para o Angular |

Em desenvolvimento a string de conexão fica no `appsettings.Development.json`.
Em produção usa variável de ambiente diretamente no servidor ou Azure App Service.
O arquivo `appsettings.Development.json` não vai para o repositório.

---

## Fontes de Dados Públicos Mapeadas

| Dado | Fonte | Endpoint |
|---|---|---|
| População e faixas etárias | IBGE / SIDRA | sidra.ibge.gov.br |
| IDHM | Atlas Brasil | atlasbrasil.org.br |
| Equipamentos culturais | IBGE MUNIC / SNIIC | dados.gov.br |
| Projetos culturais aprovados | Salic / MinC | api.salic.cultura.gov.br |
| Estádios e arenas | Ministério do Esporte | dados.gov.br |

---

## Progresso do Desenvolvimento

### Fase 0 — Fundação

- [x] Repositório criado e estrutura de pastas definida
- [x] Projeto ASP.NET Core 8 inicializado
- [x] SQL Server configurado localmente
- [x] Serilog configurado (console + arquivo diário em `logs/`)
- [x] Swagger configurado e funcionando em Development
- [x] CORS configurado para Angular em `localhost:4200`
- [x] Pipeline de middleware definido e ordenado corretamente
- [x] `appsettings.json` configurado com string de conexão
- [x] EF Core configurado com migrations habilitadas

### Fase 1 — Semana 1: Modelagem de Dados

- [x] `BaseEntity` criada com Id (GUID), CreatedAt, UpdatedAt, IsActive
- [x] Entidades criadas: User, Organization, Project, ProjectMember, ProjectTask, ProjectDocument, ProjectEvent, ProjectStatusHistory
- [x] Entidade `Cidade` criada com dados geográficos fixos
- [x] Entidade `IndicadorCidade` criada com população, faixas etárias, equipamentos culturais, equipamentos esportivos e índices calculados por IA
- [x] Enums definidos para roles, status, tipos de evento, segmento cultural, status de tarefa, prioridade e tipo de documento
- [x] `CultivaDbContext` configurado com DbSets, chaves compostas, precisão decimal, índices, Global Query Filters e cascade delete
- [x] Migration inicial gerada e aplicada no banco
- [x] Pipeline Salic iniciada (`salic_client.py`)

### Fase 1 — Semana 2: Autenticação

- [ ] Adicionar `SenhaHash` e `SenhaSalt` na entidade `User`
- [ ] Instalar e configurar `Microsoft.AspNetCore.Authentication.JwtBearer`
- [ ] Adicionar `UseAuthentication` no pipeline do `Program.cs`
- [ ] Implementar `AuthController` com endpoints de login e registro
- [ ] Autenticação social com Google via Azure AD B2C

### Fase 1 — Semanas 3 e 4: Controllers e Frontend

- [ ] Controller de Projetos (CRUD completo)
- [ ] Controller de Usuários e Organizações
- [ ] Frontend Angular — tela de login
- [ ] Frontend Angular — dashboard de projetos

### Fase 2 — Dados e Inteligência

- [ ] Pipeline Salic completa com carga no banco
- [ ] Pipeline IBGE (SIDRA) para popular `IndicadorCidade`
- [ ] Pipeline MUNIC para equipamentos culturais por cidade
- [ ] Cálculo de `IndicePotencialCultural` e `IndiceDeficitCultural`
- [ ] Integração com Atlas Brasil para IDHM por cidade