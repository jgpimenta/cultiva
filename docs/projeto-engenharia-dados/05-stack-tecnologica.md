# CulturaHub — Stack Tecnológica e Plano por Linguagem

> Justifica cada escolha de linguagem, framework e serviço, mapeia onde cada uma aparece e indica critérios para evolução.

---

## 1. Mapa-resumo por linguagem

| Linguagem | Onde usar | Por quê |
|---|---|---|
| **C# (.NET 8)** | APIs principais, microsserviços de domínio (identity, cadastros, workflow, tasks, notifier, search, admin) | É sua principal expertise; ecossistema Azure maduro; performance; tipagem forte ajuda em domínios com regras complexas |
| **TypeScript / Angular 18** | Frontend PWA, componentes de UI, formulários reativos, *design system* | Mantém um único stack no front; PWA oficial; ecossistema Material/Angular CDK |
| **Node 20 (TypeScript)** | Conectores de ingestão (APIs públicas, scraping responsável), webhooks, *glue code* assíncrono | Excelente para I/O, integrações REST/GraphQL, SDKs oficiais de Google/YouTube/Meta |
| **Python 3.12** | AI Gateway (orquestração multimodal), scripts de ETL pesado, jobs em Functions, protótipos de ciência de dados | SDKs nativos Azure OpenAI, Content Understanding, Speech, scikit-learn, pandas |
| **SQL (Postgres T-SQL)** | Procedures analíticas em Fabric/Postgres | Padrão SQL quando performance importa |
| **Bicep / Terraform** | IaC | Idiomático Azure, declarativo |

> **Opcional para roadmap v3**: **.NET MAUI** (app nativo), **Rust** em hot-paths de extração, **Go** em conectores de altíssimo throughput.

---

## 2. Frontend

- **Angular 18** com **standalone components** e *signals*.
- **Angular Material** como base visual; **Angular CDK** para drag-and-drop (Kanban), *virtual scroll*, acessibilidade.
- **NgRx Signal Store** para estado de UI; evita a curva do RxJS puro.
- **Angular Service Worker** (`@angular/pwa`) com estratégia:
  - App shell: *install mode* `prefetch`.
  - API: `freshness` com timeout 3s → fallback `performance`.
- **i18n**: `@angular/localize`, XLIFF em `src/locales/{pt-BR,pt-PT,en}.xlf`.
- **Charts**: **ngx-charts** (D3) ou **ECharts** (mais leve em mobile).
- **Formulários**: Reactive Forms com **FluentValidation** espelhado no backend.
- **Testes**: Jest + Testing Library + Playwright (E2E + visual).
- **Lighthouse** mínimo: PWA ≥ 90, Performance ≥ 85, Accessibility ≥ 95.

## 3. Backend .NET

- **.NET 8 LTS** (AspNetCore 8.0), C# 12.
- **Arquitetura interna**: Clean Architecture (Domain, Application, Infrastructure, Api) + Vertical Slices por feature.
- **ORM**: **EF Core 8** com Npgsql; migrations geradas e versionadas.
- **Validação**: **FluentValidation**.
- **Resiliência**: **Polly** (retry, circuit breaker, timeout).
- **Mapeamento**: **Mapster** (leve e rápido) ou AutoMapper.
- **Logging**: **Serilog** → Application Insights.
- **Tracing**: **OpenTelemetry .NET**.
- **Auth**: **Microsoft.Identity.Web** (Entra ID) + **OpenIddict** se houver tenancy própria.
- **Jobs**: **Hangfire** sobre Postgres (alternativa leve ao Functions) para rotinas administrativas.
- **Testes**: xUnit + FluentAssertions + Testcontainers.

## 4. Backend Node (ingestão)

- **Node 20 LTS**, **TypeScript 5**, **tsx** para dev, **esbuild** para build.
- **Framework**: **Fastify** (performance) + **Zod** para validação.
- **HTTP client**: **undici** (rápido) com retry/backoff.
- **Scraping**: **Playwright** (sites com JS) ou **cheerio** (HTML estático), sempre respeitando `robots.txt` e com *rate limiting*.
- **SDKs**: `@azure/storage-blob`, `@azure/service-bus`, `googleapis`, `meta-cloud-api`.
- **Testes**: Vitest + Nock para mocks de HTTP.

## 5. Backend Python (AI)

- **Python 3.12**, **FastAPI**, **Uvicorn**, **Pydantic v2**.
- **Azure SDK**: `azure-ai-documentintelligence`, `azure-ai-contentunderstanding`, `azure-ai-vision-videoindexer`, `azure-cognitiveservices-speech`, `openai` (Azure).
- **Orquestração**: **LangChain** ou **Semantic Kernel** (Python) — escolha recomendada: **Semantic Kernel** por integração nativa com .NET e Microsoft Fabric.
- **RAG**: **Azure AI Search** (vetorial + lexical + filtros).
- **Vector store**: AI Search (índice `culturahub-rag`) com embeddings `text-embedding-3-large`.
- **OCR local opcional**: **Tesseract 5** via `pytesseract` (pré-triagem).
- **ASR**: **Azure Speech** (PT-BR/PT-PT, com diarização).
- **Testes**: pytest + pytest-asyncio + responses (mocks).

## 6. Banco de dados

| Banco | Uso | Justificativa |
|---|---|---|
| **Azure Database for PostgreSQL Flexible Server** | Dados transacionais, RBAC, RLS | Familiaridade, RLS maduro, extensões úteis (`pg_trgm`, `pgvector` opcional) |
| **Azure Cosmos DB for NoSQL** | Insights de IA, chunks RAG, conversas, notificações | Schema flexível, escala global, TTL nativo |
| **Microsoft Fabric (Lakehouse + Warehouse)** | Bronze/Silver/Gold, modelo dimensional, ML | Integração nativa com ADLS, Power BI, Synapse |
| **Azure Cache for Redis** | Sessões, rate-limit, deduplicação | Latência, atomicidade |

## 7. IA multimodal — Azure como hub

- **Azure AI Content Understanding** (em Foundry Tools): unifica documentos, áudio, imagem e vídeo com esquemas personalizados.
- **Azure AI Document Intelligence**: extração determinística de campos para documentos estruturados (formulários, editais padronizados).
- **Azure AI Video Indexer**: 30+ modelos em pipeline (transcrição, OCR de tela, faces, tópicos, *keyframes*).
- **Azure AI Speech**: STT com diarização PT-BR/PT-PT; TTS para resumos em áudio.
- **Azure OpenAI**: `gpt-4o` para síntese e raciocínio; `gpt-4o-mini` para triagem barata; `text-embedding-3-large` para embeddings.
- **Azure AI Search**: índice híbrido (BM25 + vetor) com *semantic ranker*.
- **Defender for AI**: monitora prompts/respostas para PII e jailbreak.

## 8. DevOps e plataforma

| Categoria | Ferramenta |
|---|---|
| Repositório | GitHub (monorepo) |
| CI/CD | GitHub Actions + Azure Pipelines (alternativa) |
| Registry | Azure Container Registry (ACR) |
| IaC | **Bicep** (primário), Terraform (multi-cloud se necessário) |
| Secrets | Azure Key Vault + Managed Identity |
| Feature flags | Azure App Configuration |
| Observabilidade | Application Insights + Log Analytics + Grafana Cloud |
| Segurança | Defender for Cloud, Defender for Storage, Defender for AI |
| Mensageria | Azure Service Bus (Standard) |
| Notificação | Azure Communication Services (E-mail + SMS) + Meta Cloud API (WhatsApp) |

## 9. Bibliotecas e padrões transversais

- **Validação**: JSON Schema (contratos), Zod/Class-validator (Node), FluentValidation (.NET), Pydantic (Python).
- **Logs estruturados**: Serilog (.NET), pino (Node), structlog (Python).
- **Tracing**: OpenTelemetry SDK em todas as linguagens.
- **Feature flags**: `Microsoft.FeatureManagement` (.NET), `unleash-client` (Node/Python).
- **Tratamento de erros**: ProblemDetails (RFC 7807) padronizado.
- **Segurança**: OWASP ASVS 4.0 como checklist; SAST (CodeQL), DAST (OWASP ZAP), SCA (Dependabot + Trivy).

## 10. Critérios de escolha (quando há opções)

| Critério | Peso | Como medir |
|---|---|---|
| Maturidade no Azure | Alto | Suporte oficial da Microsoft, exemplos, SLA |
| Adequação ao time | Alto | Sua expertise em C#, demanda de aprender Angular/Node/Python |
| Performance | Médio | Latência P95, throughput por vCPU |
| Custo | Médio | TCO por tenant/100 editais |
| Lock-in | Médio | Existência de porta de saída (ex.: OpenAI ↔ outro provedor) |

## 11. Quando **não** usar

- **Não usar Cosmos DB** para dados fortemente relacionais (use Postgres).
- **Não usar Service Bus** para sincrônico do usuário (chamada direta).
- **Não usar Video Indexer** para PDFs (use Document Intelligence).
- **Não usar GPT-4o** para tarefas triviais de classificação (use `gpt-4o-mini` ou modelo local leve).
- **Não usar Spark/Fabric** para CRUD (use Postgres).

## 12. Plano de aprendizado (para você)

| Semana | Foco | Atividade |
|---|---|---|
| 1–2 | Angular essencial | Refazer UI de login + lista de projetos em standalone |
| 3–4 | Node + TypeScript | Implementar conector SALIC com Fastify + Zod |
| 5–6 | Python para IA | Subir AI Gateway mínimo com OpenAI e RAG sobre AI Search |
| 7–8 | DevOps Azure | Provisionar tudo com Bicep + GitHub Actions |
| 9+ | Integrações | YouTube/Meta, Notifier, Mobile-first |