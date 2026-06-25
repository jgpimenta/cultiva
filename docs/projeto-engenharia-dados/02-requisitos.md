# CulturaHub — Requisitos Funcionais e Não Funcionais

> Documento vivo de requisitos. Cada requisito recebe um identificador `RF-###` (funcional) ou `RNF-###` (não funcional) para rastreabilidade com histórias, testes e arquitetura.

---

## 1. Convenções

- **RF** = Requisito Funcional (comportamento observável do sistema).
- **RNF** = Requisito Não Funcional (qualidade, restrição, governança).
- Cada requisito tem: descrição, ator(es), prioridade (MoSCoW), critério de aceite.
- Prioridades: **M**ust, **S**hould, **C**ould, **W**on't (nesta versão).

---

## 2. Personas × Áreas funcionais

| Área | Personas |
|---|---|
| Autenticação e identidade | Todos |
| Cadastros (projetos, proponentes, equipe, editais) | Produtor, artista, gestor |
| Workflow de aprovação | Produtor, parecerista, gestor |
| Tarefas e cronograma | Produtor, equipe |
| Notificações | Todos |
| Análise de IA | Produtor, parecerista, gestor |
| Gestão (analytics, dashboards) | Gestor, administrador |
| Admin (tenant, billing, RBAC) | Administrador |
| Dados públicos (ingestão) | Sistema (background) |

---

## 3. Requisitos Funcionais

### 3.1 Autenticação e identidade

| ID | Descrição | Atores | Prioridade | Critério de aceite |
|---|---|---|---|---|
| RF-001 | Login por e-mail com link mágico (OTP) e/ou Microsoft Entra ID | Todos | M | E-mail válido recebe link de 10 min; sessão é JWT de 1 h + refresh de 24 h |
| RF-002 | Login social via Google (Gmail) e Microsoft | Todos | S | OAuth2 Authorization Code com PKCE |
| RF-003 | Recuperação de senha por e-mail | Todos | M | Token de uso único, expiração 30 min |
| RF-004 | MFA opcional (TOTP e SMS) | Todos | S | Habilitável por usuário; obrigatório para perfil Admin |
| RF-005 | Aceite de Termos e Política de Privacidade versionados | Todos | M | Registro de versão, data/hora, IP e hash do documento aceito |

### 3.2 Cadastros

| ID | Descrição | Atores | Prioridade | Critério de aceite |
|---|---|---|---|---|
| RF-010 | Cadastro de proponente (PF/PJ) com CNPJ/CPF, endereço, razão social, dados bancários | Produtor | M | Validação de CNPJ/CPF via API; armazenamento criptografado de dados sensíveis |
| RF-011 | Cadastro de equipe com papéis (coordenador, produtor, contador, parecerista) | Produtor | M | Convite por e-mail; papéis editáveis |
| RF-012 | Cadastro de projeto (título, área cultural, resumo, valor, datas, anexos) | Produtor | M | Validação de campos obrigatórios; projeto só fica “ativo” após 1 anexo |
| RF-013 | Cadastro de edital a partir de URL/PDF; ou seleção do catálogo público | Produtor | M | Cria rascunho de edital com metadados extraídos por IA |
| RF-014 | Cadastro de rubricas orçamentárias por projeto | Produtor | M | Rubricas em árvore (categoria → item); soma por categoria |
| RF-015 | Versionamento de projeto (snapshot) a cada alteração crítica | Produtor | S | Histórico imutável; diff visual entre versões |

### 3.3 Workflow e aprovações

| ID | Descrição | Atores | Prioridade | Critério de aceite |
|---|---|---|---|---|
| RF-020 | Workflow configurável por estado: rascunho → análise interna → submissão → execução → prestação de contas → arquivado | Produtor, gestor | M | Transições válidas controladas por RBAC; trilha de auditoria |
| RF-021 | Aprovações multi-nível (N níveis) com comentários obrigatórios | Gestor | M | Não avança sem decisão (aprovar/rejeitar/solicitar ajuste) |
| RF-022 | Bloqueios automáticos por regra (ex.: “projeto sem orçamento não pode submeter”) | Sistema | M | Regras em JSON, avaliadas em cada transição |
| RF-023 | SLAs por etapa (ex.: análise interna em 5 dias úteis) | Sistema | M | Alerta em T-2, T-1, T+1 |

### 3.4 Tarefas e cronograma

| ID | Descrição | Atores | Prioridade | Critério de aceite |
|---|---|---|---|---|
| RF-030 | Quadro Kanban por projeto (A fazer / Em andamento / Bloqueado / Concluído) | Equipe | M | Drag-and-drop, persistência otimista |
| RF-031 | Lista de tarefas com responsável, prazo, prioridade, anexos, comentários | Equipe | M | Notificação ao responsável na atribuição |
| RF-032 | Cronograma (Gantt simplificado) com dependências | Produtor | S | Renderização em Angular (frontend) |
| RF-033 | Templates de tarefas por tipo de edital | Produtor | S | Modelo carregado ao criar projeto a partir de edital |
| RF-034 | Subtarefas e checklists | Equipe | C | Progresso calculado automaticamente |

### 3.5 Notificações e mensageria

| ID | Descrição | Atores | Prioridade | Critério de aceite |
|---|---|---|---|---|
| RF-040 | E-mail transacional (boas-vindas, OTP, alertas, resumos) | Sistema | M | Roteamento via SendGrid/Azure Communication Services; fila Service Bus |
| RF-041 | SMS para eventos críticos (aprovação, prazo em 24 h) | Sistema | S | Azure Communication Services; opt-in por usuário |
| RF-042 | WhatsApp Business para alertas e respostas rápidas (via Meta Cloud API) | Sistema | S | Templates aprovados pela Meta; opt-in |
| RF-043 | Notificações no app (PWA push) | Todos | S | Service Worker + Web Push; agrupamento por projeto |
| RF-044 | Preferências por usuário, por canal, por tipo de evento | Todos | M | Granularidade por categoria |

### 3.6 Análise de IA multimodal

| ID | Descrição | Atores | Prioridade | Critério de aceite |
|---|---|---|---|---|
| RF-050 | Upload e leitura automática de PDF de edital com extração estruturada (áreas, itens, prazos, documentos exigidos, cláusulas) | Produtor | M | Resultado em até 2 min para PDF ≤ 50 MB; citações com página |
| RF-051 | Resumo executivo do edital (até 500 palavras) com destaques | Produtor | M | Gerado via Azure OpenAI com grounding no PDF |
| RF-052 | “Match” edital×projeto (score 0–100) com justificativa | Produtor | S | Score + 3 justificativas + itens faltantes |
| RF-053 | Análise de vídeo (pitch, making-of, vídeo-aula) com transcrição, tópicos, resumo, tags | Produtor, gestor | M | Azure AI Video Indexer; persistência do insight no projeto |
| RF-054 | Transcrição de áudio (entrevistas, áudios de prestação de contas) com diarização | Produtor | M | Azure AI Speech; suporte PT-BR/PT-PT |
| RF-055 | Classificação automática de comprovantes por rubrica na prestação de contas | Produtor | S | Modelo de classificação + revisão humana obrigatória |
| RF-056 | Chat RAG sobre o edital, projeto, anexos e dados públicos relacionados | Todos | M | Resposta com citações; recusa quando não há contexto |
| RF-057 | Geração de pareceres (análise interna, prestação de contas) com template | Parecerista | S | Rascunho + checklist de conformidade; usuário é sempre responsável |

### 3.7 Gestão (analytics)

| ID | Descrição | Atores | Prioridade | Critério de aceite |
|---|---|---|---|---|
| RF-060 | Dashboard de portfólio (projetos por estado, área, região, valor) | Gestor | M | Gráficos com filtros; export CSV |
| RF-061 | Indicadores de fomento (captações Rouanet, valores PNAB, comparativo por estado) | Gestor | M | Dados atualizados diariamente |
| RF-062 | Indicadores de execução (tarefas atrasadas, SLAs estourados, glosas) | Gestor | M | Drill-down por projeto |
| RF-063 | Indicadores de IA (edições lidas, % classificadas automaticamente, custo estimado) | Admin | S | Visão interna; exposto apenas para Admin |
| RF-064 | Relatórios agendados por e-mail (PDF/Excel) | Gestor | S | Templates salvos por usuário |

### 3.8 Administração

| ID | Descrição | Atores | Prioridade | Critério de aceite |
|---|---|---|---|---|
| RF-070 | Multi-tenant com isolamento por `tenantId` em todas as consultas | Admin | M | Row-Level Security em PostgreSQL; partição lógica em Cosmos |
| RF-071 | RBAC por papel × recurso (papéis customizáveis por tenant) | Admin | M | Matriz papel × ação × recurso |
| RF-072 | Auditoria de todas as ações sensíveis (criar/editar/excluir/baixar) | Admin | M | Log imutável; retenção 5 anos |
| RF-073 | Billing por plano (free, pro, enterprise) com medição por uso de IA | Admin | S | Stripe/Azure Billing; invoice em PDF |
| RF-074 | Catálogo de fontes de dados (habilitar/desabilitar por tenant) | Admin | S | Lista editável; nova fonte entra via conector |

### 3.9 Dados públicos e ingestão

| ID | Descrição | Atores | Prioridade | Critério de aceite |
|---|---|---|---|---|
| RF-080 | Ingestão da API do SALIC (projetos Lei Rouanet) com atualização diária | Sistema | M | Catálogo de projetos, proponentes e incentivos |
| RF-081 | Ingestão de editais públicos de fontes federais/estaduais/municipais (TransfereGov, gov.br cultura) | Sistema | M | Raspagem monitorada + carga manual assistida |
| RF-082 | Ingestão de editais lusófonos (Portugal 2030, DGArtes, ICA) | Sistema | C | Tabela dedicada; UI filtra por país |
| RF-083 | Ingestão de dados de redes sociais/YouTube para proponentes inscritos | Sistema | S | YouTube Data API + Meta Graph; sob consentimento |
| RF-084 | Upload de planilhas (Excel/CSV) por usuário com mapeamento de colunas | Produtor | M | Pré-visualização; validação por tipo; commit idempotente |

---

## 4. Requisitos Não Funcionais

### 4.1 Desempenho

| ID | Descrição | Métrica |
|---|---|---|
| RNF-001 | Latência P95 de endpoints da API | < 300 ms para GETs simples; < 1,5 s para dashboards |
| RNF-002 | Tempo de leitura de edital (PDF ≤ 50 MB) | < 2 min em P95 |
| RNF-003 | Throughput de ingestão | 1.000 registros/min por conector |
| RNF-004 | Disponibilidade | 99,9% no plano Pro (mensal) |

### 4.2 Segurança e LGPD

| ID | Descrição |
|---|---|
| RNF-010 | Criptografia em repouso (AES-256) e em trânsito (TLS 1.3) |
| RNF-011 | Dados sensíveis (CPF/CNPJ, dados bancários) com envelope encryption via Azure Key Vault |
| RNF-012 | DLP via Microsoft Purview em blobs e e-mails |
| RNF-013 | DPIA registrada; encarregado (DPO) cadastrado; política de retenção por tipo de dado |
| RNF-014 | Logs com mascaramento de PII; acesso just-in-time via PIM |
| RNF-015 | Pentest anual e SAST/DAST em CI |

### 4.3 Observabilidade

| ID | Descrição |
|---|---|
| RNF-020 | Tracing distribuído OpenTelemetry em todos os microsserviços |
| RNF-021 | Métricas em Prometheus/Grafana ou Azure Monitor |
| RNF-022 | Logs estruturados JSON correlacionados por `correlationId` |
| RNF-023 | SLOs por serviço com alertas (PagerDuty/Teams) |

### 4.4 Escalabilidade e resiliência

| ID | Descrição |
|---|---|
| RNF-030 | Stateless APIs com auto-scale horizontal (App Service/Container Apps) |
| RNF-031 | Mensageria assíncrona (Service Bus) para workflows longos |
| RNF-032 | Padrão retry exponencial + DLQ em todas as integrações externas |
| RNF-033 | Multi-região opcional (Brazil South + Southeast) com failover de leitura |

### 4.5 Acessibilidade e UX

| ID | Descrição |
|---|---|
| RNF-040 | WCAG 2.2 AA no frontend Angular |
| RNF-041 | Mobile-first responsivo (PWA instalável) |
| RNF-042 | PT-BR como idioma primário; i18n estruturado para PT-PT e EN |

### 4.6 Manutenibilidade e qualidade

| ID | Descrição |
|---|---|
| RNF-050 | Cobertura mínima de testes: 80% unit, 60% integration |
| RNF-051 | CI/CD com GitHub Actions; deploy azul/verde em App Service |
| RNF-052 | Feature flags (Azure App Configuration) para liberar IA gradualmente |
| RNF-053 | IaC com Bicep/Terraform; repositório único por ambiente |

### 4.7 Compatibilidade

| ID | Descrição |
|---|---|
| RNF-060 | Browsers suportados: últimas 2 versões de Chrome, Edge, Firefox, Safari |
| RNF-061 | Mobile: iOS 15+ (Safari), Android 10+ (Chrome) |
| RNF-062 | API REST versionada (`/api/v1`) e contrato OpenAPI publicado |

---

## 5. Matriz MoSCoW resumida

| Must (M) | Should (S) | Could (C) | Won't (W) |
|---|---|---|---|
| RF-001, 003, 005, 010, 011, 012, 013, 014, 020, 021, 022, 023, 030, 031, 040, 044, 050, 051, 053, 054, 056, 060, 061, 062, 070, 071, 072, 080, 081, 084 | RF-002, 004, 015, 032, 033, 041, 042, 043, 052, 055, 057, 063, 064, 073, 074, 083 | RF-034, 082 | App nativo iOS/Android nesta versão (PWA) |

---

## 6. Critérios de aceite globais por épico

- **Épico Autenticação**: usuário consegue entrar por e-mail + Google + Microsoft; MFA opcional; sessões auditáveis.
- **Épico Cadastros**: CRUD completo de projetos, equipe, editais e rubricas; versionamento ativo.
- **Épico Workflow**: transições controladas por RBAC, com SLAs e histórico.
- **Épico Tarefas**: Kanban funcional, notificações por e-mail, templates por edital.
- **Épico IA**: edital lido em ≤ 2 min com citações; RAG responde apenas com contexto.
- **Épico Gestão**: dashboards operacionais com dados públicos + internos, export CSV.
- **Épico Admin**: tenants isolados, billing ativo, auditoria completa.
- **Épico Dados**: 3 fontes públicas em produção no MVP, 10+ até M6.

---

## 7. Rastreabilidade

| Documento | Cobre requisitos |
|---|---|
| `03-arquitetura-dados.md` | RNF-010, RNF-020–032 |
| `04-arquitetura-aplicacao.md` | RF-001 a RF-074 (mapeados por componente) |
| `05-stack-tecnologica.md` | RNF-060–062, RNF-050–053 |
| `06-ia-multimodal.md` | RF-050 a RF-057 |
| `08-ingestao-dados-publicos.md` | RF-080 a RF-084 |
| `07-roadmap-fases.md` | MoSCoW por fase |