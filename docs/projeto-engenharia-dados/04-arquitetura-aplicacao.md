# CulturaHub — Arquitetura de Aplicação e Microsserviços

> Complementa `03-arquitetura-dados.md` com a decomposição em serviços, padrões de comunicação, segurança de API, mobile/PWA e DevOps.

---

## 1. Estilo arquitetural

- **Microsserviços modestos (modulith evolutivo)**: começamos com um App Service unificado (`Cult.Api`) e separamos por capacidade conforme a pressão (tempo, equipe, escala).
- **Backend-for-Frontend (BFF)** para Angular: GraphQL opcional, REST como contrato canônico.
- **Event-driven** para fluxos longos; **request/response** para CRUD.
- **Backend polyglot**: C# (.NET 8) no núcleo, Node em conectores de redes sociais, Python no AI Gateway.

---

## 2. Decomposição em serviços

| Serviço | Linguagem | Responsabilidade | Persistência |
|---|---|---|---|
| `cult.identity` | C# .NET 8 | Auth, sessões, RBAC, MFA, OAuth2 (Google/Microsoft) | Postgres (`app_user`, `role`) + Entra ID |
| `cult.cadastros` | C# .NET 8 | Proponentes, projetos, equipe, rubricas, anexos (metadata) | Postgres + ADLS (blobs) |
| `cult.workflow` | C# .NET 8 | Estados, transições, SLAs, aprovações | Postgres + Service Bus |
| `cult.tasks` | C# .NET 8 | Kanban, Gantt simplificado, templates | Postgres |
| `cult.notifier` | C# .NET 8 | E-mail/SMS/WhatsApp/Push com templates e preferências | Postgres + Cosmos `notifications` + Service Bus |
| `cult.ai.gateway` | Python (FastAPI) | Orquestração multimodal, Content Understanding, OpenAI, RAG | Cosmos `ai_insights` + AI Search |
| `cult.ingestion` | Node 20 (TypeScript) | Conectores públicos (SALIC, TransfereGov, gov.br, YouTube), scraping responsável | ADLS Bronze/Silver + Postgres |
| `cult.search` | C# .NET 8 | API de busca híbrida (lexical + vetorial) sobre AI Search | AI Search |
| `cult.admin` | C# .NET 8 | Tenant, plano, billing, auditoria | Postgres |
| `cult.web` | Angular 18 (PWA) | UI responsiva, push, offline leve | Static Web Apps |

> Todos os microsserviços compartilham uma **biblioteca comum** (`Cult.Shared`) com: tipos, middleware de tenant, ProblemDetails, validações, client do Service Bus, client do AI Gateway, *telemetry* (OpenTelemetry).

---

## 3. Padrões de comunicação

- **Norte-Sul** (cliente → API): HTTPS + JWT (Entra ID para usuários finais, Service Principal para integrações).
- **Leste-Oeste** (serviço ↔ serviço): três estilos conforme o caso:
  - **REST interno** com mTLS ou token de serviço (App Service Authentication).
  - **Service Bus** para fluxos assíncronos (leitura de edital, parecer, classificação de comprovante).
  - **gRPC** opcional entre `cult.cadastros` e `cult.search` quando latência importar.
- **Outbox pattern** em Postgres para garantir consistência transacional entre DB e barramento.
- **Sagas** simples (Coreografia) para fluxos multi-serviço (ex.: “submeter projeto” → cria tarefas → agenda notificações).

---

## 4. Endpoints por serviço (mapa)

```
identity          POST /auth/login, /auth/token, /auth/refresh
                  GET  /me
                  POST /admin/tenants, /admin/tenants/{id}/users

cadastros         CRUD /proponents
                  CRUD /projects
                  CRUD /projects/{id}/versions
                  POST /projects/{id}/attachments (presigned upload)
                  POST /projects/{id}/budget

workflow          POST /projects/{id}/transition
                  GET  /projects/{id}/history
                  GET  /workflow/rules

tasks             CRUD /projects/{id}/tasks
                  POST /projects/{id}/tasks/templates
                  GET  /projects/{id}/gantt

notifier          POST /notifications (interno)
                  GET  /me/preferences
                  PUT  /me/preferences
                  POST /templates (admin)

ai.gateway        POST /read-notice   { notice_id } → insight_id (async via Service Bus)
                  POST /chat          { project_id, message } → answer
                  POST /classify-accounting-doc
                  POST /generate-paracer

ingestion         POST /connectors/salic/sync (admin)
                  POST /connectors/youtube/refresh
                  POST /sheets/import

search            GET  /search?q=...&type=...

admin             GET  /audit
                  GET  /billing/usage
```

---

## 5. Mobile / PWA

- **Angular 18 + Angular Service Worker** com estratégia `performance` (pré-cache do shell, runtime cache para JSON).
- **Manifest** com ícones, *splash*, `display: standalone`, *shortcuts* (Novo projeto, Buscar edital).
- **Push** via Web Push (VAPID) → ACS Email fallback se o usuário negar.
- **Offline**: leitura de projetos recentes; criação/edição bloqueada (com aviso).
- **Adaptações mobile-first**:
  - Menu inferior com 4 ações (Projetos, Editais, Tarefas, Conta).
  - Captura de fotos para comprovantes via `<input type="file" capture>`.
  - OCR local opcional via Tesseract.js para recibos (rápido, depois enviado ao Content Understanding).
- **Migração futura para app nativo**: preferimos **.NET MAUI** (reuso de C#) e/ou **Capacitor** empacotando o Angular. Decisão no roadmap v3.

---

## 6. Segurança de aplicação

- OAuth2/OIDC com PKCE no frontend; access token em memória, refresh em cookie `HttpOnly`, `SameSite=Strict`.
- CSRF desnecessário com tokens em memória; cabeçalhos `SameSite` reforçados.
- Content Security Policy estrita; `frame-ancestors 'none'`; nonce para scripts Angular.
- Validação dupla: Angular (UX) + FluentValidation no backend (segurança).
- Saída HTML sempre via Angular (sanitização padrão); sem `innerHTML` cru.
- Uploads: presigned URLs com tempo de 5 min; verificação de MIME real; varredura com Defender for Storage.
- Auditoria de toda leitura/escrita em dados sensíveis (RF-072).

---

## 7. Padronização de erros

`application/problem+json` (RFC 7807):

```json
{
  "type": "https://culturahub/errors/rbac",
  "title": "Acesso negado",
  "status": 403,
  "detail": "Usuário não tem permissão 'project:approve' neste tenant.",
  "instance": "/api/v1/projects/abc/transition",
  "traceId": "00-...-01"
}
```

---

## 8. CI/CD

- **Repositórios**: monorepo `culturahub` com `src/`, `infra/`, `docs/`.
- **Pipelines** (GitHub Actions):
  - `ci-api`: build, test, SAST (CodeQL), SCA (Dependabot + Trivy), push de imagens para ACR.
  - `ci-web`: build Angular, lighthouse, push para Static Web Apps.
  - `ci-ai`: testes Python, container → ACR.
  - `cd-dev`: deploy automático em merge na `main`.
  - `cd-prod`: aprovação manual, *blue/green* em App Service e slot swap em Static Web Apps.
- **Ambientes**: `dev` (subscription única), `stg` (subscription Brasil), `prod` (subscription Brasil com regiões South/Southeast).
- **Feature flags** via Azure App Configuration; liberação gradual de IA por % de tenant.

---

## 9. Estratégia de testes

| Tipo | Ferramenta | Cobertura alvo |
|---|---|---|
| Unit | xUnit (.NET), Jest (Node/Angular), pytest (Python) | 80% |
| Integração | Testcontainers (Postgres, Cosmos, Service Bus emulado) | cenários críticos |
| Contrato | Pact (consumer-driven) entre `cult.cadastros` e `cult.search` | garantir compatibilidade |
| E2E | Playwright (Angular) | fluxos: login, criar projeto, ler edital, gerar parecer |
| Carga | k6 (endpoints), Locust (UI) | RNF-001 a RNF-003 |
| Segurança | OWASP ZAP (DAST), CodeQL (SAST), Trivy (SCA) | em CI |
| Visual | Percy ou Chromatic | regressão de UI |

---

## 10. Plano de resiliência

- **Retries exponenciais** com jitter em todas as chamadas externas; abortar após 5 tentativas.
- **Circuit breaker** (Polly no .NET, opossum no Node, pybreaker no Python).
- **DLQ** para mensagens não processadas; alerta + ferramenta de replay.
- **Idempotência**: `Idempotency-Key` em POSTs críticos (criar projeto, anexar).
- **Quarentena** de uploads: arquivos ficam em `temp/` até validação; *move* atômico para `bronze/`.

---

## 11. Internacionalização e localização

- `@angular/localize` + arquivos XLIFF por idioma.
- Data/número no padrão pt-BR por padrão; *toggle* em `me`.
- *Glossário* Purview alinhado com terminologia cultural (Pronac, FAC, Proac, PNAB).

---

## 12. Decisões a revisar no futuro

| Tópico | Gatilho | Possível revisão |
|---|---|---|
| GraphQL BFF | Mobile com 5+ telas críticas | Adicionar Apollo/HotChocolate |
| Separação de `cult.tasks` | Time dedicado e > 5k usuários ativos | Extrair para serviço próprio |
| gRPC interno | Latência P95 > 200 ms em buscas | Migrar `/search` |
| MAUI mobile | Demanda de push rico + câmera avançada | Adicionar app nativo |