# CulturaHub — Fluxos de IA Multimodal

> Detalha como documentos, vídeos, áudios e dados são lidos, interpretados e indexados. Cobre pipelines, *grounding*, RAG, classificação, sumarização, segurança e custos.

---

## 1. Mapa de serviços de IA (Azure)

| Modalidade | Serviço principal | Modelo | Quando usar |
|---|---|---|---|
| **Documentos (PDF, DOCX, imagens)** | Azure AI Content Understanding (Foundry Tools) + Azure AI Document Intelligence | Pré-built analyzers (document, layout) + LLM opcional | Editais, contratos, planilhas escaneadas, comprovantes |
| **Vídeo** | Azure AI Video Indexer (cloud) | 30+ modelos (transcrição, tópicos, faces, OCR de tela, *keyframes*) | Pitch de projeto, vídeo-aula, making-of, vídeo-aula de prestação de contas |
| **Áudio** | Azure AI Speech (STT) + Content Understanding (audio) | Whisper-like + diarização | Entrevistas, áudios de reunião, áudios de prestação |
| **Imagem (sem doc)** | Azure AI Vision (4.0) + Content Understanding | OCR, descrição, *tagging* | Fotos de evento, cartazes, banners |
| **Texto/LLM** | Azure OpenAI | `gpt-4o`, `gpt-4o-mini`, `text-embedding-3-large` | Síntese, raciocínio, *function calling* |
| **Busca** | Azure AI Search | Híbrido (BM25 + vetor) + *semantic ranker* | RAG |
| **Proteção** | Defender for AI + Content Filters Azure OpenAI | Classificadores PII/jailbreak | Toda chamada LLM |

> Observação: o **Azure AI Content Understanding** (em *preview*) unificou **Document Intelligence** e a análise multimodal (imagem/áudio/vídeo) sob a família *Foundry Tools*, simplificando o pipeline. Vamos trabalhar com **duas camadas**: (1) Content Understanding para multimodal/structured e (2) Document Intelligence para casos determinísticos de alta volumetria.

---

## 2. Pipeline padrão de “leitura de edital”

### 2.1 Diagrama

```
[Upload PDF] ─► [Blob temp/] ─► [Func: validar] ─► [Service Bus: notice.reading.requested]
                                                            │
                                                            ▼
                                            [AI Gateway (Python/FastAPI)]
                                                            │
                            ┌───────────────────────────────┼───────────────────────────────┐
                            ▼                               ▼                               ▼
                [Content Understanding]          [Document Intelligence]               [Speech? — só se vídeo]
                  (analyzer: notice)              (form prebuilt-layout)
                            │                               │
                            └───────────────┬───────────────┘
                                            ▼
                                [Cosmos ai_insights (raw + citações)]
                                            │
                                            ▼
                                    [Chunking + Embeddings]
                                            │
                                            ▼
                                  [AI Search índice rag]
                                            │
                                            ▼
                          [OpenAI: sumarização + extração estruturada]
                                            │
                                            ▼
                      [Service Bus: notice.reading.completed] ─► [App grava notice_item]
```

### 2.2 Etapas detalhadas

1. **Upload**: presigned URL → blob `temp/<tenant>/<sha256>.pdf`. Verificação de MIME real e antivírus (Defender for Storage).
2. **Validação inicial**: tamanho ≤ 50 MB, ≤ 200 páginas, idioma detectado (PT-BR/PT-PT/EN).
3. **Content Understanding (document)** — analyzer customizado “notice-v1” com *schema*:
   ```json
   {
     "eligibility": [{"area":"string","item":"string","restriction":"string"}],
     "required_docs": [{"name":"string","format":"string","notes":"string"}],
     "financial": {"total":0.0,"min":0.0,"max":0.0,"counterpart_pct":0.0,"items":["string"]},
     "timeline": {"open_at":"date","close_at":"date","execution_window_days":0},
     "critical_clauses": [{"topic":"string","quote":"string","page":0}],
     "geographic_scope": {"uf":["string"],"city":["string"]}
   }
   ```
   Saída em JSON com **citações** (página + *bbox*) e **confiança** por campo.
4. **Document Intelligence** em paralelo (layout, tabelas, pares chave-valor) — usado para reconciliação determinística quando o Content Understanding tem baixa confiança.
5. **Persistência**: Cosmos `ai_insights` (raw) + Postgres `notice_item` (normalizado).
6. **Indexação RAG**: chunks de ~1.000 tokens com overlap 150; embeddings com `text-embedding-3-large`; indexação em AI Search com campos `tenantId`, `noticeId`, `area`, `data_publicacao`.
7. **Sumarização**: GPT-4o recebe o JSON estruturado e o top-3 de chunks relevantes; gera *summary_md* com **citações explícitas** e recusa campos ausentes.
8. **Notificação**: tópico `notice.reading.completed` → SignalR hub → UI atualiza.

### 2.3 Critérios de aceitação
- Processar PDF de 30 MB / 80 páginas em **< 2 min (P95)**.
- Citações presentes em **≥ 90%** dos campos extraídos.
- Sumarização com **grounding** verificado: cada afirmação cita trecho do documento.
- Falso positivo crítico (valor, prazo, área) ≤ 2%; revisão humana sempre disponível.

---

## 3. RAG (Retrieval-Augmented Generation)

### 3.1 Caso de uso: chat com contexto do projeto
- Pergunta do usuário sobre o edital, sobre o projeto, sobre prestações anteriores.
- Pipeline:
  1. **Reformulação** da pergunta (HyDE/“step-back”) com `gpt-4o-mini`.
  2. **Recuperação híbrida** (AI Search) filtrada por `tenantId` e tipos permitidos.
  3. **Rerank** com *semantic ranker* do AI Search.
  4. **Composição do prompt** com:
     - System: persona (“Você é um assistente de fomento cultural…”), regras de segurança, formato JSON de saída.
     - Contexto: top-K chunks com metadados.
     - Histórico: últimas N mensagens (resumidas).
  5. **Geração** com `gpt-4o` + **content filter** + PII redaction (Presidio).
  6. **Resposta** inclui `citations[]` com IDs e trechos; UI destaca.

### 3.2 Segurança no RAG
- Filtro obrigatório por `tenantId` em todas as queries.
- Bloqueio de prompt injection (regex + classificador dedicado).
- Conteúdos com classificação “confidencial” ou “LGPD-sensível” são excluídos por padrão; só liberados com *override* justificado.
- Logs com mascaramento de PII.

### 3.3 Avaliação de qualidade
- Dataset dourão de 50 perguntas por área cultural.
- Métricas: Faithfulness (resposta suportada pelo contexto), Answer Relevance, Citation Recall, Latência, Custo.
- Ferramenta: **RAGAS** + painel interno em Grafana.

---

## 4. Análise de vídeo

### 4.1 Pipeline
1. Upload para `videos/` no ADLS.
2. Trigger para Service Bus → AI Gateway.
3. **Video Indexer**: indexação (transcrição, tópicos, *keyframes*, OCR de tela, pessoas).
4. Armazenamento no Cosmos `ai_insights` (`type=video`); persistência de URL pública de player (token de 24h).
5. **Sumarização multimodal** com `gpt-4o` (entradas: *keyframes* + transcrição + tópicos).
6. **Indexação RAG** dos chunks textuais derivados (transcrição + tópicos).
7. UI exibe player, transcrição com busca, tópicos clicáveis, resumo, *tags*.

### 4.2 Custos
- Plano *pay-as-you-go*: ~US$ 0,001/min para indexação; minutos indexados são grandes consumidores — controlar com **pré-filtragem** (duração > 1 min, *bitrate* mínimo, *consent* do titular).

---

## 5. Áudio (STT)

- Azure Speech com **diarização** PT-BR/PT-PT; reconhecimento contínuo para áudios longos.
- Saída em Cosmos `ai_insights` (`type=audio`) com `segments[]`.
- Indexação RAG; UI com transcrição sincronizada.

---

## 6. Classificação de comprovantes (prestação de contas)

### 6.1 Pipeline
1. Upload da foto/PDF do comprovante.
2. Document Intelligence extrai texto bruto e estrutura (campos: data, valor, CNPJ/CPF, fornecedor).
3. Classificador em **dois estágios**:
   - **Leve** (`gpt-4o-mini` ou modelo BERT fine-tunado): sugere rubrica, com score.
   - **Pesado** (`gpt-4o`): valida em casos de baixa confiança.
4. Resultado grava em `accounting_doc.ai_classification` (rubrica, confiança, justificativa).
5. Revisão humana obrigatória; em modo *auto-approve* apenas se confiança > 0,95 e regras (limite por rubrica, fornecedor não bloqueado).

### 6.2 Modelo de classificação (opcional, *fine-tune*)
- 12 rubricas padrão: recursos humanos; serviços técnicos; locação; transporte; hospedagem; alimentação; comunicação; material de consumo; material permanente; impostos; taxas; outros.
- *Fine-tune* de `gpt-4o-mini` ou **BERTimbau** (PyTorch + Transformers) com 1k exemplos rotulados por cliente.
- Avaliação: F1 macro ≥ 0,85 antes de promover para produção.

---

## 7. Geração de pareceres

- Template Jinja-like por tipo (análise interna, prestação de contas, due diligence).
- LLM recebe: contexto (projeto + edital + histórico + rubricas) + checklist de conformidade + tom de voz.
- Saída em **markdown estruturado** com seções obrigatórias (objeto, execução financeira, conformidade, recomendações).
- **Humano sempre revisa** antes de publicar; o sistema registra `reviewed_by`, `reviewed_at`, `version`.

---

## 8. Guardrails e LGPD

- **Content filter** Azure OpenAI habilitado (filtros Hate/Violence/Sexual/Self-harm default + filtros customizados para PII).
- **Microsoft Presidio** em pré-processamento (remoção de PII dos logs) e pós-processamento (mascaramento em respostas).
- **Direitos do titular**: API de exportação e exclusão por usuário; *soft purge* em Cosmos (TTL curto) + *hard delete* em Postgres via job.
- **Logs de auditoria** com `actor`, `purpose`, `data_categories`.
- **Classificação de dados** no Purview (Público, Interno, Confidencial, Restrito).

---

## 9. Custos e otimização

| Vetor | Estratégia |
|---|---|
| Tokens | Resumir contexto; usar `gpt-4o-mini` para triagem; cache de prompts (Azure OpenAI *prompt caching* quando disponível) |
| Embeddings | Batch (até 1.000 textos/chamada); reuso entre features; reindexação noturna |
| Vídeo | Limitar resolução/duração na indexação; thumbnails de baixa resolução |
| STT | Diarização opcional; cancelamento de jobs longos sem uso |
| RAG | Limitar top-K (5–8); usar *semantic ranker*; filtrar por tenant/categoria antes do LLM |
| Storage | Camadas: Hot para Gold, Cool para Silver, Archive para Bronze (> 90 dias) |

**Limite por tenant**: cada tenant tem cota mensal de “unidades de IA” (1 unidade = 1 chamada gpt-4o ou equivalente); excedente é cobrado ou bloqueado.

---

## 10. Pipeline de avaliação contínua

- **Regressão de prompts**: suíte com 100 cenários por capability (leitura, RAG, classificação, parecer).
- **Comparação A/B** entre versões de modelo e de prompt (via Azure AI Foundry Experiments).
- **Feedback do usuário** (👍/👎 + comentário) registrado para re-treino futuro.
- **Dataset governance** com Purview; nenhuma PII em datasets de treino sem consentimento.

---

## 11. Roadmap de IA por fase

| Fase | Capabilities |
|---|---|
| **MVP** | Leitura de edital (PDF) + RAG básico + classificação de rubricas com humano no loop |
| **Beta** | Análise de vídeo + sumários multimodais + parecer automático (rascunho) |
| **GA** | Auto-aprovação de comprovantes com confiança alta; agente de “match edital×projeto” |
| **Enterprise** | Multi-modelo (Azure OpenAI + provedor alternativo); agentes autônomos com Semantic Kernel |