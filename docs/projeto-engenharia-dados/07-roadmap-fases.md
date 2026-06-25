# CulturaHub — Roadmap de Implementação por Fases

> Plano em 5 fases, do *fundação* ao *Enterprise*. Critérios de aceite verificáveis em cada fase.

---

## Visão em fases

```
F0 Fundação ─► F1 MVP ─► F2 Beta ─► F3 GA ─► F4 Enterprise
  (4 sem)       (8 sem)    (8 sem)     (6 sem)    (contínuo)
```

Cada fase termina com **release notes**, **demo gravada**, **métricas de telemetria ativas** e **LGPD readiness check**.

---

## F0 — Fundação (4 semanas)

**Objetivo**: infraestrutura pronta, identidades, observabilidade, segurança de base e o “Hello World” ponta a ponta.

| Trilha | Entregáveis | Critério de aceite |
|---|---|---|
| **Cloud** | Subscription Brasil, VNet, Key Vault, App Insights, Log Analytics, dashboards base | Recursos *tagged*; alertas básicos (5xx, latência) |
| **IaC** | Repositório `infra/` com Bicep: networking, ACR, App Service plan, Function plan, Storage Account, Service Bus, Postgres, Cosmos | `bicep deploy` reproduz ambiente dev em < 20 min |
| **CI/CD** | GitHub Actions: lint, build, test, scan (Trivy + CodeQL), deploy em slot `dev` | Deploy automático em merge na `main` |
| **Frontend shell** | Angular 18 PWA com Material, i18n, design tokens, login (placeholder), layout responsivo | Lighthouse PWA ≥ 90 |
| **Backend shell** | `cult.identity` (Entra ID B2C), `/me`, ProblemDetails, OTel, Serilog | Login funcional end-to-end |
| **Dados** | Tenant, app_user, role, audit_log | CRUD básico, RLS ativo |
| **Admin** | Painel de tenants (criar, desativar) | Apenas admin global |
| **LGPD** | Política de privacidade v1, termos de uso, DPO cadastrado, DPIA inicial | Documentos publicados |
| **Segurança** | Defender for Cloud ON, policies (região, tags), WAF preview | Recomendações “Healthy” em recursos críticos |

**Definition of Done (DoD)**: ambiente `dev` estável; uma página Angular consumindo a API; um tenant criado; um login realizado; logs e traces visíveis no App Insights.

---

## F1 — MVP (8 semanas) — **foco do produto**

**Objetivo**: validar a tese com 50 produtoras-piloto. Entrega valor fim-a-fim para os casos de uso 1–4 (Jobs to be done).

### Entregas por épico

| Épico | Entregas |
|---|---|
| **Auth** | Login e-mail (link mágico), Google, Microsoft; MFA opcional; aceite de termos |
| **Cadastros** | CRUD de proponente, projeto, equipe, rubricas, anexos; versionamento; upload de planilhas |
| **Ingestão pública** | Conector SALIC (diário) + carga manual de editais (CSV/PDF) |
| **IA — leitura de edital** | Pipeline Content Understanding + Document Intelligence + GPT-4o + RAG (AI Search) |
| **Workflow** | Estados, transições, RBAC, SLAs, histórico, notificações |
| **Tarefas** | Kanban, templates por edital, comentários |
| **Notificação** | E-mail (ACS), preferências |
| **Gestão** | Dashboard de portfólio (Power BI Embedded) |
| **Mobile** | PWA instalável, push básico, captura de fotos |

### Critérios de aceite

- **CA-1**: Um produtor consegue entrar, criar projeto, anexar PDF de edital, ler edital, criar tarefas, submeter ao workflow, receber e-mail de aprovação. **Tudo isso pelo celular (PWA)**.
- **CA-2**: Parecerista consegue abrir 10 editais em sequência, ler cada um em ≤ 2 min, salvar itens extraídos.
- **CA-3**: Gestor vê no dashboard: 30 projetos por estado, áreas e regiões; exporta CSV.
- **CA-4**: SALIC atualizado diariamente; novos projetos aparecem no feed.
- **CA-5**: LGPD: export e exclusão funcional por usuário.

### Métricas

- Tempo médio de leitura de edital: alvo ≤ 2 min.
- Taxa de projetos que concluem workflow: ≥ 60% em piloto.
- WAU por tenant: ≥ 3 usuários.
- NPS interno (piloto): ≥ 40.

### Riscos ativos

- Custo de IA multimodal (mitigar com quotas por tenant).
- Adoção do PWA no celular (UX testada com 5 produtores).

---

## F2 — Beta (8 semanas)

**Objetivo**: expandir IA multimodal, integrações sociais e qualidade operacional.

### Entregas

| Épico | Entregas |
|---|---|
| **IA multimodal** | Análise de vídeo (Video Indexer), STT com diarização (Speech), chat RAG sobre projeto + anexos |
| **Ingestão** | TransfereGov (raspagem monitorada), gov.br Cultura, PNAB, YouTube Data API |
| **Notificação** | SMS (ACS), WhatsApp Business (Meta Cloud API) |
| **IA — prestação de contas** | Classificador de comprovantes (com humano no loop); parecer automático (rascunho) |
| **Gestão** | Indicadores de execução (tarefas atrasadas, SLAs); relatórios agendados |
| **Mobile** | Modo offline (consulta), templates de tarefas por edital, fotos em comprovantes |
| **Admin** | Catálogo de fontes de dados (ligar/desligar por tenant); billing básico |
| **Internacional** | pt-PT (Portugal 2030) opcional |
| **Qualidade** | Testes de carga (k6), Pact, RAGAS em CI |

### Critérios de aceite

- **CA-1**: Leitura de vídeo retorna transcrição, tópicos, resumo, *tags* em ≤ 5 min para clipes de 10 min.
- **CA-2**: Classificador de comprovantes sugere rubrica certa em ≥ 80% (F1 ≥ 0,85).
- **CA-3**: SMS/WhatsApp entregues em ≤ 30 s após evento.
- **CA-4**: API sustenta 200 RPS com P95 < 300 ms (k6).
- **CA-5**: Catálogo Purview com ≥ 80% dos ativos classificados.

### Métricas

- Custo médio de IA por edital: ≤ US$ 0,20.
- Acurácia do classificador: F1 macro ≥ 0,85.
- Taxa de abertura de WhatsApp: ≥ 70%.

---

## F3 — GA (6 semanas)

**Objetivo**: produto pronto para comercialização ampla; SaaS robusto.

### Entregas

| Épico | Entregas |
|---|---|
| **IA avançada** | Agente de “match edital×projeto” com justificativa; auto-aprovação de comprovantes com confiança > 0,95 |
| **Gestão** | Indicadores de impacto sociocultural (cruzamento com IBGE, IPEA, Mapa Cultural) |
| **Admin** | Billing completo (Stripe/Azure Billing), faturas em PDF, portal do cliente |
| **Mobile** | Melhorias PWA, preparação para wrapper nativo (Capacitor/MAUI) |
| **Dados** | Modelo dimensional completo no Fabric; dashboards em Power BI Embedded |
| **Internacional** | pt-PT e en-US |
| **Segurança** | Pentest externo, SOC 2 Tipo I (preparação), ISO 27001 (preparação) |
| **Resiliência** | Multi-região ativa (passivo para Pro, ativo para Enterprise) |
| **Catálogo** | Marketplace de conectores (Light) |

### Critérios de aceite

- **CA-1**: SLA 99,9% cumprido por 30 dias consecutivos.
- **CA-2**: Onboarding self-service: novo tenant em ≤ 10 min.
- **CA-3**: Cobrança recorrente sem erros; invoice enviada automaticamente.
- **CA-4**: LGPD: encarregado responde solicitações em ≤ 15 dias.
- **CA-5**: 10 fontes públicas integradas e estáveis.

### Métricas

- MRR conforme meta (ver README).
- Churn mensal < 3%.
- Tempo médio de onboarding < 10 min.

---

## F4 — Enterprise (contínuo)

**Objetivo**: contratos de maior valor, integrações profundas, agentes autônomos.

### Entregas contínuas

| Épico | Entregas |
|---|---|
| **Mobile nativo** | .NET MAUI ou Capacitor com câmera avançada, push rico, biometria |
| **Integrações** | SAP (PRODESP/Protheus), TOTVS, Open Finance, ERPs públicos |
| **Agentes** | Semantic Kernel: agente de “montagem de proposta”, agente de “prestação de contas”, agente de “match de patrocínio” |
| **Multi-modelo** | Suporte a provedor alternativo de LLM (porta de saída) |
| **White-label** | Tema, domínio e e-mail por tenant |
| **Compliance** | SOC 2 Tipo II, ISO 27001 |
| **Observabilidade** | SLOs por tenant; “status page” interno |
| **Internacional** | EN/ES; expansão para Mercosul |

---

## Marcos de decisão entre fases

| Marco | Pergunta a responder | Ação se “sim” |
|---|---|---|
| **F0 → F1** | Infra reproduzível e LGPD readiness OK? | Liberar F1 |
| **F1 → F2** | 30+ tenants piloto usando semanalmente por 4 semanas? | Liberar F2 |
| **F2 → F3** | Custo de IA sob controle e SLA 99,5% por 30 dias? | Liberar F3 |
| **F3 → F4** | Receita sustentada + 1 cliente enterprise? | Iniciar F4 |

---

## Equipe e papéis (sugestão mínima)

| Papel | Qtd | Foco |
|---|---|---|
| Tech Lead / Arquiteto | 1 | .NET, Azure, decisões |
| Backend .NET | 2 | API, integrações, RBAC |
| Frontend Angular | 1 | UI, PWA, acessibilidade |
| Dados / IA (Python) | 1 | AI Gateway, RAG, avaliação |
| DevOps / SRE | 0,5 | IaC, CI/CD, observabilidade |
| Design (UX/UI) | 0,5 | Pesquisa, prototipação |
| Product Manager | 0,5 | Discovery, priorização |

> Em início solo, comece por Tech Lead + Frontend (Angular) + um *pair* em Python/IA, usando templates Bicep prontos e *GitHub Copilot* para acelerar.

---

## Estimativa de custo mensal (Azure) — *starter*

| Serviço | SKU | USD/mês (estimado) |
|---|---|---|
| App Service P0v3 × 2 | plano Linux | 80 |
| Functions Premium EP1 | 1 | 75 |
| Static Web Apps Standard | 1 | 9 |
| API Management Standard V2 | 1 | 150 |
| Postgres Flexible B2ms | 1 | 35 |
| Cosmos DB serverless | 1 | 20 |
| Storage Account (Hot) | 1 | 30 |
| Service Bus Standard | 1 | 10 |
| AI Search S1 | 1 | 250 |
| Azure OpenAI (gpt-4o + mini) | pay-as-you-go | 200–600 |
| Content Understanding | pay-as-you-go | 50–200 |
| Video Indexer | pay-as-you-go | 0–100 |
| Application Insights + Log Analytics | pay-as-you-go | 80 |
| ACS Email/SMS | pay-as-you-go | 20 |
| Key Vault | Standard | 1 |
| **Total** | | **≈ US$ 1.000–1.700** |

> *Premissas*: 30 tenants, 200 editais lidos/mês, 50h de vídeo, 30k e-mails, 5k SMS. Multiplique linearmente para escala.

---

## Dependências externas críticas

- **API SALIC** (MinC) — rate limit e instabilidade histórica; cache e DLQ obrigatórios.
- **TransfereGov** — sem SLA formal; scraping monitorado.
- **YouTube Data API** — quota diária (10k unidades); solicitar *quota extension*.
- **Meta Cloud API (WhatsApp)** — aprovação de templates e qualidade do número.
- **ACS Email** — domínio verificado (DKIM/SPF/DMARC).

---

## Como você consome este roadmap

1. **Aceite a fase F0 como plano da primeira sprint**; monte a infra com Bicep.
2. **Em paralelo, comece o Angular** com login e layout.
3. **Em paralelo, estude Python + Azure OpenAI** com um *Hello RAG*.
4. **A cada 2 semanas**, revise marcos e ajuste escopo antes de avançar de fase.
5. **Mantenha este documento vivo**: ADRs (ver `03-arquitetura-dados.md`), changelog e métricas por release.