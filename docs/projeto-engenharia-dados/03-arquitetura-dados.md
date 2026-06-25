# CulturaHub — Modelo de Dados e Arquitetura de Soluções

> Documento único cobrindo (a) arquitetura lógica e física da solução, (b) modelo relacional/dimensional, (c) camadas de dados no Azure, (d) contrato de API e mensageria.

---

## 1. Princípios de arquitetura

1. **Data lakehouse + camadas Gold para consumo**: ADLS Gen2 → Bronze (raw) → Silver (limpo/enriquecido) → Gold (modelado para o app).
2. **Polyglot persistence** consciente: PostgreSQL Flexível para dados transacionais e RBAC; Cosmos DB para documentos semi-estruturados (análises de IA, embeddings) com chave de partição por `tenantId`.
3. **Event-driven sempre que possível**: workflows longos (leitura de edital, parecer, prestação de contas) via Service Bus.
4. **IA desacoplada**: Content Understanding + OpenAI atrás de um *AI Gateway* interno com throttling, cache e auditoria.
5. **Multi-tenant com isolamento lógico**: `tenantId` em todas as tabelas; Row-Level Security (RLS) em PostgreSQL.
6. **LGPD-by-design**: minimização, pseudonimização, retenção configurável e *right to be forgotten* via Azure SQL/Postgres + Soft Purge no Cosmos.

---

## 2. Arquitetura lógica (alto nível)

```
                ┌─────────────────────────────────────────────────────────┐
                │                  Frontend PWA (Angular)                │
                │  Static Web Apps + CDN + Service Worker (push)         │
                └────────────────────────────┬────────────────────────────┘
                                             │ HTTPS / OIDC
                ┌────────────────────────────▼────────────────────────────┐
                │             API Gateway (Azure API Management)          │
                └────────────────────────────┬────────────────────────────┘
                                             │
                ┌───────────────┬────────────┼────────────┬──────────────┐
                │               │            │            │              │
        ┌───────▼──────┐ ┌──────▼──────┐ ┌───▼────────┐ ┌─▼───────────┐ ┌─▼────────────┐
        │ Auth Service │ │ Cadastros   │ │ Workflow   │ │ IA Gateway  │ │ Ingestão     │
        │ (.NET 8)     │ │ (.NET 8)    │ │ (.NET 8)   │ │ (Python)    │ │ (Node/Python)│
        └───────┬──────┘ └──────┬──────┘ └───┬────────┘ └─┬───────────┘ └─┬────────────┘
                │               │            │            │              │
                └───────────────┴─────┬──────┴────────────┴──────────────┘
                                      │
                ┌─────────────────────▼──────────────────────────────────┐
                │                  Service Bus (tópicos/filas)            │
                └─────────────────────┬──────────────────────────────────┘
                                      │
   ┌──────────────┬──────────────────┼───────────────┬───────────────────┐
   │              │                  │               │                   │
┌──▼──────┐  ┌────▼──────┐  ┌────────▼───────┐ ┌─────▼─────┐   ┌─────────▼─────────┐
│Postgres │  │ Cosmos DB │  │ ADLS Gen2      │ │ AI Search │   │ Azure OpenAI /    │
│(RDBMS)  │  │(NoSQL)    │  │ Bronze/Silver/ │ │(vetorial) │   │ Content Underst./ │
│         │  │           │  │ Gold           │ │           │   │ Video Indexer /   │
└─────────┘  └───────────┘  └────────────────┘ └───────────┘   │ Speech             │
                                                                 └────────────────────┘
                                              ▲
                ┌─────────────────────────────┴──────────────────────────┐
                │      Microsoft Fabric (Lakehouse + Warehouse)         │
                │      Purview (catálogo, lineage, DLP)                 │
                └────────────────────────────────────────────────────────┘
```

---

## 3. Arquitetura física no Azure (Zonas e recursos)

### 3.1 Regiões e residência
- **Primária**: Brazil South (São Paulo).
- **Secundária (somente leitura / DR)**: Brazil Southeast (Rio).
- Dados sensíveis permanecem em território brasileiro.

### 3.2 Recursos por ambiente (dev / stg / prod)

| Componente | Serviço | Observação |
|---|---|---|
| Frontend | Azure Static Web Apps | Free/Standard; CI do Angular; PWA + Service Worker |
| API pública | API Management (Standard V2) | throttling, OAuth2, OpenAPI portal dev |
| Microsserviços | Azure App Service (Linux, P0v3+) ou Container Apps | HPA por fila CPU |
| Funções/eventos | Azure Functions (Premium EP1) | consumo: triggers HTTP, Timer, Service Bus, Blob |
| Banco relacional | Azure Database for PostgreSQL Flexible Server | Burstable B2s (dev) → GP 4 vCore (prod) |
| Banco documentos | Azure Cosmos DB for NoSQL (serverless em dev) | chave de partição `tenantId` |
| Cache | Azure Cache for Redis (C0/C1) | sessões, deduplicação, rate-limit |
| Mensageria | Azure Service Bus (Standard) | tópicos `edital.ingestion`, `edital.reading`, `paracer.generation`, `notification.dispatch` |
| Storage dados | ADLS Gen2 (StorageV2) | containers `bronze`, `silver`, `gold`, `temp` |
| Catálogo/linhagem | Microsoft Purview | scan contínuo ADLS + Postgres + Cosmos |
| Busca | Azure AI Search (S1+) | índices vetoriais por domínio (edital, projeto, comprovante) |
| IA generativa | Azure OpenAI (gpt-4o, gpt-4o-mini) | content filter padrão |
| IA multimodal | Azure AI Content Understanding | modos standard/pro; analytics document/audio/video |
| Vídeo | Azure AI Video Indexer (cloud) | account trial para protótipo; pago em prod |
| Voz | Azure AI Speech | STT PT-BR/PT-PT com diarização |
| Notificação | Azure Communication Services (Email + SMS) + Meta Cloud API (WhatsApp) | templates por canal |
| Identidade | Microsoft Entra ID (B2C para clientes finais + tenant interno) | MFA condicional |
| Secrets | Azure Key Vault + Managed Identity | nenhum secret em código |
| Observabilidade | Application Insights + Log Analytics + Grafana Cloud | dashboards compartilhados |
| CI/CD | GitHub Actions + Bicep/Terraform | provisionamento IaC |

### 3.3 Conectividade e rede

- VNet por ambiente com subnets privadas para Postgres, Functions, App Service VNet Integration.
- Private Endpoints para Storage, Service Bus, Cosmos, Key Vault, AI Search, OpenAI.
- API Management com VNet interna e NSG.
- DNS privado `privatelink.*.core.windows.net`.

---

## 4. Camadas de dados (medallion)

### 4.1 Bronze — ingestão bruta
- Arquivos como chegam: JSON das APIs (SALIC, TransfereGov), HTML scrapeado, PDFs originais, CSVs manuais.
- Path: `abfss://bronze@<storage>.dfs.core.windows.net/<fonte>/<yyyy>/<mm>/<dd>/<id>.<ext>`.
- Metadados em `bronze/_meta/ingestion_run.json` (origem, hash, timestamp, total).

### 4.2 Silver — limpo, deduplicado, normalizado
- Schema-on-read → schema-on-write: tabelas Delta/Parquet.
- Padronização de campos: CNPJ/CPF, datas (ISO 8601), moedas, endereços.
- Deduplicação por chave natural (`proponente.cnpj + projeto.id_externo`).

### 4.3 Gold — modelado para consumo
- Star schema com fatos e dimensões no Microsoft Fabric.
- Tabelas: `fact_projeto_captacao`, `fact_projeto_execucao`, `dim_proponente`, `dim_edital`, `dim_area_cultural`, `dim_regiao`, `dim_tempo`.

### 4.4 Catálogo e linhagem
- Purview registra: ativo → owner → classificação → linhagem (origem → bronze → silver → gold → app).
- Glossário de termos: “Pronac”, “Edital”, “Rubrica”, “Incentivador”, “Comprovante”.

---

## 5. Modelo relacional (PostgreSQL) — núcleo transacional

### 5.1 Convenções
- Primary keys UUIDv7.
- Timestamps `timestamptz` UTC.
- `tenant_id UUID NOT NULL` em toda tabela de negócio; RLS habilitado.
- Auditoria: `created_at`, `created_by`, `updated_at`, `updated_by`, `deleted_at` (soft delete).

### 5.2 Tabelas principais (DDL resumido)

```sql
-- Tenants
CREATE TABLE tenant (
  id            UUID PRIMARY KEY,
  slug          VARCHAR(64) UNIQUE NOT NULL,
  name          VARCHAR(200) NOT NULL,
  plan          VARCHAR(20) NOT NULL DEFAULT 'free',
  status        VARCHAR(20) NOT NULL DEFAULT 'active',
  created_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Usuários (espelho da Entra ID)
CREATE TABLE app_user (
  id            UUID PRIMARY KEY,
  tenant_id     UUID NOT NULL REFERENCES tenant(id),
  entra_oid     VARCHAR(64) NOT NULL,
  email         VARCHAR(200) NOT NULL,
  display_name  VARCHAR(200),
  locale        VARCHAR(8) DEFAULT 'pt-BR',
  status        VARCHAR(20) NOT NULL DEFAULT 'active',
  UNIQUE (tenant_id, entra_oid)
);

-- Papéis (RBAC) por tenant
CREATE TABLE role (
  id            UUID PRIMARY KEY,
  tenant_id     UUID NOT NULL REFERENCES tenant(id),
  name          VARCHAR(64) NOT NULL,
  permissions   JSONB NOT NULL,
  UNIQUE (tenant_id, name)
);

CREATE TABLE user_role (
  user_id       UUID REFERENCES app_user(id),
  role_id       UUID REFERENCES role(id),
  PRIMARY KEY (user_id, role_id)
);

-- Proponentes (PF ou PJ)
CREATE TABLE proponent (
  id            UUID PRIMARY KEY,
  tenant_id     UUID NOT NULL REFERENCES tenant(id),
  kind          VARCHAR(2) NOT NULL,         -- PF / PJ
  cnpj_cpf      VARCHAR(14) NOT NULL,        -- criptografado em coluna separada
  legal_name    VARCHAR(255) NOT NULL,
  trade_name    VARCHAR(255),
  state         CHAR(2),
  city          VARCHAR(120),
  bank_account  JSONB,                       -- criptografado
  created_at    TIMESTAMPTZ NOT NULL DEFAULT now(),
  UNIQUE (tenant_id, cnpj_cpf)
);

-- Projetos
CREATE TABLE project (
  id            UUID PRIMARY KEY,
  tenant_id     UUID NOT NULL REFERENCES tenant(id),
  proponent_id  UUID REFERENCES proponent(id),
  title         VARCHAR(255) NOT NULL,
  area          VARCHAR(40),                 -- musica, audiovisual, teatro, patrimonio, livro, museus
  summary       TEXT,
  total_budget  NUMERIC(16,2),
  start_date    DATE,
  end_date      DATE,
  status        VARCHAR(30) NOT NULL DEFAULT 'draft', -- draft, analysis, submitted, executing, accounting, archived
  current_version INT NOT NULL DEFAULT 1,
  created_by    UUID REFERENCES app_user(id),
  created_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);
CREATE INDEX ix_project_tenant_status ON project (tenant_id, status);

CREATE TABLE project_version (
  id            UUID PRIMARY KEY,
  project_id    UUID NOT NULL REFERENCES project(id),
  version       INT NOT NULL,
  snapshot      JSONB NOT NULL,
  created_by    UUID REFERENCES app_user(id),
  created_at    TIMESTAMPTZ NOT NULL DEFAULT now(),
  UNIQUE (project_id, version)
);

-- Editais (catálogo + editais internos)
CREATE TABLE notice (
  id              UUID PRIMARY KEY,
  source          VARCHAR(40) NOT NULL,    -- salic, transferegov, pnaboravanca, manual, url
  external_id     VARCHAR(80),
  title           VARCHAR(255) NOT NULL,
  agency          VARCHAR(200),
  published_at    DATE,
  deadline_at     DATE,
  url             TEXT,
  pdf_blob_path   TEXT,                    -- ADLS
  summary_md      TEXT,
  eligibility     JSONB,                   -- itens extraídos por IA
  total_funding   NUMERIC(16,2),
  status          VARCHAR(30) NOT NULL DEFAULT 'active',
  ingested_at     TIMESTAMPTZ NOT NULL DEFAULT now(),
  UNIQUE (source, external_id)
);

-- Itens de edital extraídos (rubricas, documentos exigidos)
CREATE TABLE notice_item (
  id            UUID PRIMARY KEY,
  notice_id     UUID NOT NULL REFERENCES notice(id),
  kind          VARCHAR(30) NOT NULL,      -- eligible_item, required_doc, restriction
  description   TEXT NOT NULL,
  citations     JSONB                     -- [{page, snippet}]
);

-- Match edital × projeto
CREATE TABLE notice_match (
  id              UUID PRIMARY KEY,
  notice_id       UUID NOT NULL REFERENCES notice(id),
  project_id      UUID NOT NULL REFERENCES project(id),
  score           NUMERIC(5,2) NOT NULL,   -- 0-100
  reasons         JSONB,                   -- justificativas
  missing_items   JSONB,
  computed_at     TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Workflow e aprovações
CREATE TABLE workflow_state (
  id            UUID PRIMARY KEY,
  project_id    UUID NOT NULL REFERENCES project(id),
  from_state    VARCHAR(30),
  to_state      VARCHAR(30) NOT NULL,
  decided_by    UUID REFERENCES app_user(id),
  comment       TEXT,
  decided_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Tarefas (Kanban)
CREATE TABLE task (
  id            UUID PRIMARY KEY,
  project_id    UUID NOT NULL REFERENCES project(id),
  parent_id     UUID REFERENCES task(id),
  title         VARCHAR(255) NOT NULL,
  description   TEXT,
  assignee_id   UUID REFERENCES app_user(id),
  status        VARCHAR(20) NOT NULL DEFAULT 'todo',
  priority      VARCHAR(10) NOT NULL DEFAULT 'med',
  due_date      DATE,
  completed_at  TIMESTAMPTZ,
  created_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Anexos (metadata; arquivos no ADLS)
CREATE TABLE attachment (
  id            UUID PRIMARY KEY,
  project_id    UUID NOT NULL REFERENCES project(id),
  uploader_id   UUID REFERENCES app_user(id),
  blob_path     TEXT NOT NULL,
  mime_type     VARCHAR(80),
  size_bytes    BIGINT,
  purpose       VARCHAR(40),             -- edital, planilha, video, comprovante
  ai_insight_id UUID,                    -- FK para Cosmos
  created_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Prestação de contas
CREATE TABLE accounting_doc (
  id            UUID PRIMARY KEY,
  project_id    UUID NOT NULL REFERENCES project(id),
  rubric        VARCHAR(80),
  amount        NUMERIC(16,2),
  doc_date      DATE,
  attachment_id UUID REFERENCES attachment(id),
  status        VARCHAR(20) NOT NULL DEFAULT 'pending',  -- pending, approved, rejected
  reviewed_by   UUID REFERENCES app_user(id),
  reviewed_at   TIMESTAMPTZ,
  ai_classification JSONB,
  created_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Auditoria
CREATE TABLE audit_log (
  id            UUID PRIMARY KEY,
  tenant_id     UUID NOT NULL,
  actor_id      UUID,
  action        VARCHAR(80) NOT NULL,
  resource      VARCHAR(80) NOT NULL,
  resource_id   UUID,
  payload       JSONB,
  ip            INET,
  ua            TEXT,
  occurred_at   TIMESTAMPTZ NOT NULL DEFAULT now()
);
CREATE INDEX ix_audit_tenant_time ON audit_log (tenant_id, occurred_at DESC);

-- Preferências de notificação
CREATE TABLE notification_pref (
  user_id       UUID REFERENCES app_user(id),
  channel       VARCHAR(20) NOT NULL,    -- email, sms, whatsapp, push
  event_type    VARCHAR(60) NOT NULL,
  enabled       BOOLEAN NOT NULL DEFAULT TRUE,
  PRIMARY KEY (user_id, channel, event_type)
);
```

### 5.3 RLS (Row-Level Security)

```sql
ALTER TABLE project ENABLE ROW LEVEL SECURITY;
CREATE POLICY project_tenant_isolation ON project
  USING (tenant_id = current_setting('app.current_tenant')::uuid);
```

O `app.current_tenant` é injetado pelo middleware de tenant (sessão JWT ou header interno).

---

## 6. Modelo dimensional (Gold — Fabric)

```
dim_proponente (sk_proponente, cnpj_cpf_hash, nome, uf, porte)
dim_edital     (sk_edital, fonte, agencia, area, valor_total, publicado_em, encerra_em)
dim_area_cultural (sk_area, nome, macro_area)
dim_regiao     (sk_regiao, uf, municipio, microrregiao)
dim_tempo      (sk_tempo, data, ano, mes, trimestre, semestre)
dim_fonte_publ (sk_fonte, nome_fonte, tipo)

fact_projeto_captacao
  (sk_projeto, sk_proponente, sk_edital, sk_area, sk_regiao, sk_tempo,
   valor_solicitado, valor_aprovado, valor_captado, status)

fact_projeto_execucao
  (sk_projeto, sk_tempo, sk_area, tarefas_total, tarefas_atrasadas, valor_executado)

fact_ia_consumo
  (sk_tenant, sk_tempo, sk_servico, chamadas, tokens_in, tokens_out, custo_brl)
```

---

## 7. Modelo NoSQL (Cosmos DB)

- **Database**: `culturahub`
- **Containers**:

| Container | Chave de partição | Conteúdo |
|---|---|---|
| `ai_insights` | `tenantId` | Resultado de Content Understanding / OpenAI: schema JSON + citações + confiança |
| `rag_chunks` | `tenantId` | Chunks para AI Search (1 doc = N chunks) com `id_embedding` |
| `notifications` | `tenantId` | Fila de envio; status e retries |
| `conversations` | `tenantId` | Sessões de chat RAG |

- TTL configurável por container (ex.: `ai_insights` TTL 180 dias, redutível por tenant).

---

## 8. Mensageria (Service Bus)

| Tópico | Produtor | Consumidores | Conteúdo |
|---|---|---|---|
| `notice.ingestion.requested` | App, Scheduler | Ingestão | URL ou caminho do PDF |
| `notice.ingestion.completed` | Ingestão | App (notifica UI) | metadados básicos |
| `notice.reading.requested` | App | IA Gateway | notice_id |
| `notice.reading.completed` | IA Gateway | App, AI Search | insight_id |
| `paracer.requested` | App | IA Gateway | project_id + contexto |
| `paracer.completed` | IA Gateway | App | parecer_draft_id |
| `accounting.classification.requested` | App | IA Gateway | accounting_doc_id |
| `notification.dispatch` | App | Notifier (Email/SMS/WhatsApp/Push) | recipient + template |

DLQ em cada tópico; alertas após 3 retries.

---

## 9. Contrato de API (amostra)

REST + JSON, versionada em `/api/v1`. OAuth2 (Entra ID) + JWT interno para microsserviços. OpenAPI 3.1 publicada no portal dev.

```
POST   /api/v1/auth/login                { email } → { magic_link_sent: true }
POST   /api/v1/auth/token                { code } → { access_token, refresh_token }
GET    /api/v1/projects                  → ProjectSummary[]
POST   /api/v1/projects                  ProjectCreate → Project
GET    /api/v1/projects/{id}             → ProjectDetail
PATCH  /api/v1/projects/{id}             → Project
POST   /api/v1/projects/{id}/transition  { to_state, comment } → WorkflowState
GET    /api/v1/notices                   → NoticeSummary[]
POST   /api/v1/notices/from-url          { url } → Notice (rascunho)
POST   /api/v1/notices/{id}/read         → 202 Accepted; webhook no reading.completed
POST   /api/v1/projects/{id}/chat        { message } → RagAnswer { text, citations[] }
GET    /api/v1/tasks?projectId=...       → Task[]
POST   /api/v1/tasks                     TaskCreate → Task
POST   /api/v1/accounting/docs           (multipart) → AccountingDoc
GET    /api/v1/dashboards/portfolio      → PortfolioMetrics
```

**Códigos**: 200/201/202/204, 400 (validação), 401 (auth), 403 (RBAC), 404, 409 (conflito de versão), 422 (regras de negócio), 429 (rate-limit), 5xx (com `correlationId`).

---

## 10. Segurança

- Managed Identity em todos os serviços; nenhum secret em código.
- Key Vault para secrets, chaves de API (Google, YouTube, Meta, Twilio-like via ACS).
- Azure Policy: negar recursos fora das regiões Brasil; exigir tags `tenant`, `env`, `owner`.
- Defender for Cloud ativado; recomendações tratadas em SLA.
- WAF no API Management (OWASP 3.1).
- Rate-limit por tenant e por usuário; *circuit breaker* em integrações externas.

---

## 11. Estratégia de observabilidade

- OpenTelemetry SDK em .NET, Node e Python → OTLP → Application Insights + Grafana Cloud (fallback).
- SLOs: disponibilidade 99,9% (Pro), latência P95 < 300 ms (GETs), < 1,5 s (dashboards), tempo de leitura edital < 2 min (P95).
- Alertas via Azure Monitor Action Group → Teams.
- Log retention: Application Insights 90 dias; Log Analytics 1 ano para auditoria.

---

## 12. Disaster Recovery

- Backups automáticos: Postgres PITR 35 dias; Cosmos continuous backup 30 dias; ADLS GRS.
- Runbooks em `internal/runbooks/` com testes trimestrais.
- RPO 1 h, RTO 4 h (plano Pro); RTO 1 h (Enterprise, multi-região ativa).

---

## 13. Decisões arquiteturais registradas (ADRs)

| ADR | Decisão | Motivo |
|---|---|---|
| ADR-001 | Multi-tenant lógico (não físico) para MVP | Reduz custo e complexidade inicial; isolável depois |
| ADR-002 | PostgreSQL para núcleo transacional | Familiaridade da equipe, RLS maduro, custo |
| ADR-003 | Cosmos DB para resultados de IA e RAG | Schema flexível, escala global, TTL nativo |
| ADR-004 | Medallion (Bronze/Silver/Gold) no ADLS + Fabric | Padrão Microsoft, suporte nativo a Delta/Parquet |
| ADR-005 | Service Bus ao invés de Event Grid/Storage Queues | Necessidade de tópicos, DLQ, sessões, ordenação |
| ADR-006 | AI Gateway interno | Padronizar throttling, cache, auditoria, fallback entre provedores |
| ADR-007 | PWA em vez de app nativo no v1 | Velocidade de lançamento e redução de custo |
| ADR-008 | Bicep (com fallback Terraform) para IaC | Idiomático Azure, ótimo suporte da Microsoft |