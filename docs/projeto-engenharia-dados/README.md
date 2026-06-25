# CulturaHub — Documentação de Visão e Escopo do Produto

> Plataforma SaaS multi-tenant para **projetos culturais**: descoberta de editais e oportunidades de fomento, gestão de projetos, prestação de contas assistida por IA multimodal e análise de impacto sociocultural.

**Versão:** 1.0
**Data:** 2026-06-25
**Status:** Documentação de discovery (pré-implementação)

---

## 1. Contexto e motivação

O setor cultural brasileiro é sustentado por um ecossistema fragmentado de fomento (Lei Rouanet/Salic, PNAB, FAC, Proac, Portugal 2030, editais municipais/estaduais, fundos setoriais) onde:

- Proponentes (produtoras, ONGs, coletivos, artistas) gastam horas consultando dezenas de portais públicos.
- Editais e contratos são PDFs longos, com cláusulas difíceis de comparar.
- Prestações de contas são manuais, frágeis e geram glosas.
- Produtores, pareceristas, captadores e patrocinadores não têm uma visão integrada de quem está propondo o quê, em qual região, com qual histórico.
- Há pouca inteligência sobre o impacto real dos projetos (público atendido, cidades, execução financeira).

**CulturaHub** ataca esses quatro pontos: (1) concentrar oportunidades, (2) ler editais com IA, (3) gerenciar projetos e tarefas, (4) analisar prestação de contas e impacto.

---

## 2. Proposta de valor (uma frase)

> *"Do edital ao impacto, em um só lugar — CulturaHub usa IA para ler editais, organizar propostas e acompanhar a execução dos projetos culturais, conectando dados públicos de fomento, gestão de equipe e prestação de contas."*

---

## 3. Personas (usuários primários)

| Persona | Necessidades | Valor entregue |
|---|---|---|
| **Produtor cultural** (PME/produtora) | Encontrar editais compatíveis, montar propostas, gerenciar equipe | Curadoria por IA, "match" edital×projeto, cronograma e tarefas |
| **Artista / coletivo** | Linguagem simples, orçamento enxuto, baixa burocracia | Cadastro de projeto mínimo viável, checklist de documentos |
| **Parecerista / consultor** | Analisar muitos projetos rapidamente | Resumo executivo, extração de cláusulas, comparativos |
| **Gestor público** (municipal/estadual) | Visão de portfólio, prestação de contas, indicadores | Dashboard regional, alertas, relatórios automáticos |
| **Captador / patrocinador** | Identificar bons projetos para investir | Ranking, due diligence documental, histórico do proponente |
| **Administrador da plataforma** | Suportar tenants, billing, modelos | Console interno, logs, gestão de usuários |

---

## 4. Casos de uso (Jobs to be done)

1. **Descobrir editais**: acompanhar PNAB, Rouanet, FAC, Proac, Portugal 2030 e editais privados em um único feed; receber alerta quando um edital novo casa com o perfil de um projeto.
2. **Analisar edital automaticamente**: enviar PDF do edital e receber resumo executivo, áreas elegíveis, itens financiáveis, prazos, documentos exigidos e cláusulas críticas.
3. **Cadastrar e estruturar projeto**: criar projeto a partir de um edital (template), com orçamento, equipe, cronograma, anexos.
4. **Gerenciar execução**: tarefas (Kanban/Gantt), aprovações, comentários, anexos, notificações por e-mail/SMS/WhatsApp.
5. **Executar prestação de contas assistida por IA**: classificar comprovantes por rubrica, conferir limites, detectar divergências, gerar pareceres automáticos.
6. **Analisar impacto**: cruzar dados públicos (IBGE, IPEA, Mapa Cultural, SALIC) com dados do projeto para estimar alcance e desfechos.
7. **Colaborar com stakeholders externos**: patrocinadores, pareceristas e gestores com acesso granular por projeto.

---

## 5. Diferenciação

- **IA multimodal ponta a ponta** (documentos + vídeos + áudio + dados tabulares) com citação e *grounding* via Azure AI Content Understanding + AI Search.
- **Multi-fonte nativo**: APIs públicas brasileiras e lusófonas como cidadãos de primeira ordem, não como "uploads".
- **LGPD-by-design** com Microsoft Purview (catálogo + lineage + DLP) e residência de dados no Azure Brasil (South/Southeast).
- **Multi-tenant SaaS** com personalização por área (música, audiovisual, teatro, patrimônio, livro, museus).

---

## 6. Hipótese de MVP

> Se entregarmos (a) um agregador de editais com curadoria por IA, (b) leitura automática de editais em PDF e (c) gestão mínima de projeto (Kanban + anexos + tarefas) para 50 produtoras-piloto em até 90 dias, então pelo menos 30% delas manterão uso semanal em 60 dias, validando a tese de "IA + dados públicos = produtividade no fomento cultural".

---

## 7. Métricas de sucesso

| Categoria | KPI | Meta M0–M3 | Meta M6 |
|---|---|---|---|
| Aquisição | Tenants ativos | 50 | 500 |
| Engajamento | WAU/tenant | ≥3 usuários | ≥8 |
| IA | Editais lidos automaticamente/mês | 200 | 5.000 |
| IA | % de prestações de contas com parecer automático aceito | — | 70% |
| Receita | MRR (R$) | R$ 25k | R$ 180k |
| Dados | Fontes integradas | 3 (SALIC, gov.br, manual) | 10+ |

---

## 8. Fora de escopo (v1)

- App mobile nativo (entrega como PWA instalável; app nativo é roadmap v3).
- Pagamentos diretos a fornecedores (integração futura com bancos via Open Finance).
- Streaming de conteúdo cultural (curadoria apenas, não hospedagem de mídia).
- Marketplace de patrocínio ativo (matching será "passivo" em v1).

---

## 9. Riscos e mitigações

| Risco | Prob. | Impacto | Mitigação |
|---|---|---|---|
| Indisponibilidade/quebra das APIs públicas | Média | Alta | Camada de ingestão com retry, fila, cache em ADLS + fallback para CSV manual |
| Custo de IA multimodal | Alta | Média | Pré-filtragem por regras, modelos pequenos para triagem, OpenAI apenas para síntese |
| LGPD e dados sensíveis (artistas, jovens) | Média | Alta | Purview, criptografia em repouso e em trânsito, DLP, retenção configurável, DPIA desde a v1 |
| Adoção cultural baixa | Média | Alta | Co-criação com 5 produtoras-piloto, UX em PT-BR com terminologia do setor |
| Mudanças em editais/legislação | Alta | Média | Agentes monitorando Diário Oficial + MinC + gov.br, alerta em 24h |

---

## 10. Índice da documentação

| # | Arquivo | Conteúdo |
|---|---|---|
| 01 | `01-visao-produto.md` | (Este documento) Visão, personas, KPIs e escopo |
| 02 | `02-requisitos.md` | Requisitos funcionais (RF-###) e não funcionais (RNF-###) |
| 03 | `03-arquitetura-dados.md` | Arquitetura lógica/física, modelo relacional e dimensional, medallion |
| 04 | `04-arquitetura-aplicacao.md` | Microsserviços, padrões de comunicação, PWA, CI/CD |
| 05 | `05-stack-tecnologica.md` | Justificativa por linguagem e por serviço Azure |
| 06 | `06-ia-multimodal.md` | Pipelines de IA (docs, vídeo, áudio), RAG, custos, guardrails |
| 07 | `07-roadmap-fases.md` | F0→F4 com critérios de aceite e custos Azure |
| 08 | `08-ingestao-dados-publicos.md` | Catálogo de fontes, conectores, catálogo Purview |

---

## 11. Decisões-chave (resumo executivo)

| Tema | Decisão | Documento |
|---|---|---|
| Foco do produto | **Projetos culturais** (Rouanet, PNAB, FAC, Proac, Portugal 2030) | 01 |
| Autenticação | **E-mail** + Google/Microsoft + MFA opcional | 02 |
| Mobile | **PWA** instalável (nativo fica para v3) | 04 |
| IA | **Completa** (docs + vídeos + áudios + dados) | 06 |
| Hospedagem | **100% Azure** (Brasil South primário, Southeast DR) | 03 |
| Stack | **.NET 8 + Angular 18 + Node 20 + Python 3.12** | 05 |
| Dados | **PostgreSQL** transacional + **Cosmos** IA + **ADLS/Fabric** lakehouse | 03 |
| Catálogo | **Microsoft Purview** + medallion Bronze/Silver/Gold | 03/08 |
| Mensageria | **Service Bus** com DLQ e outbox | 03 |
| Notificação | **ACS (E-mail/SMS)** + **Meta Cloud API (WhatsApp)** + Web Push | 02 |

---

## 12. Próximos passos sugeridos

1. Validar escopo com 5 produtoras-piloto.
2. Provisionar ambiente Azure Brasil (dev/stg/prod) seguindo `07-roadmap-fases.md` (F0).
3. Subir o esqueleto do AI Gateway (Python) e do conector SALIC (Node) como prova de conceito.
4. Revisar decisões de stack com a equipe (ver `05-stack-tecnologica.md`).
5. Iniciar desenho da identidade visual e do *design system* em Angular.