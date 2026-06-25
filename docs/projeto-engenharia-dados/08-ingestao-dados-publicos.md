# CulturaHub — Plano de Ingestão de Dados Públicos e Privados

> Catálogo de fontes, conectores, frequência, mapeamento para o modelo Gold e governança. Inclui fontes “inusitadas” solicitadas.

---

## 1. Princípios de ingestão

1. **Fonte primeiro**: cada conector tem *owner*, *frequência*, *SLA de disponibilidade*, *plano de contingência*.
2. **Idempotência**: re-rodar o conector não duplica dados; usa *chave natural*.
3. **Camadas claras**: Bronze (cru) → Silver (limpo) → Gold (modelado).
4. **Catálogo**: tudo entra no Purview com classificação e owner.
5. **LGPD**: nenhuma PII entra em datasets sem necessidade; quando entrar, com prazo de retenção.
6. **Respeito às APIs**: limites de taxa, *User-Agent* identificado, `robots.txt` para *scraping*.

---

## 2. Catálogo de fontes

### 2.1 Federais (Brasil)

| Fonte | Tipo | URL/Endpoint | Conteúdo | Frequência | Plano de contingência |
|---|---|---|---|---|---|
| **SALIC (MinC)** | API REST HAL+JSON/XML/CSV | `https://api.salic.cultura.gov.br` | Projetos Lei Rouanet (Pronac, proponentes, incentivadores, captação, execução) | Diária | Cache 7 dias; CSV manual via *Salic Comparar* |
| **TransfereGov** | Portal + scraping monitorado | `https://www.transferegov.sistema.gov.br` | Convênios, termos de fomento, editais FNCA, PNAB | Diária | Capturas via Playwright; fallback RSS/URLs estáveis |
| **Portal gov.br Cultura** | HTML + listas | `https://www.gov.br/cultura` | Editais publicados pelo MinC e vinculadas | Diária | Snapshot semanal em ADLS Bronze |
| **PNAB / Aldir Blanc** | APIs e PDFs | Variável por chamada | Editais da Política Nacional Aldir Blanc 2 | Por evento | Alerta por *e-mail* quando novo edital é publicado |
| **FNC (Fundo Nacional da Cultura)** | Portal | `https://www.gov.br/cultura/pt-br/assuntos/fomento-a-cultura` | Chamadas públicas, projetos apoiados | Semanal | Captura HTML |
| **Comprasnet / Compras.gov** | API REST | `https://compras.dados.gov.br` | Licitações de prefeituras/estados (cultura) | Diária | CSV por órgão |
| **Portal da Transparência** | API REST | `https://api.portaldatransparencia.gov.br` | Repasses, convênios por CNPJ | Diária | Cache em Postgres |

### 2.2 Estaduais e municipais

| Fonte | Conteúdo | Acesso |
|---|---|---|
| **Proac (SP)**, **FAC (BA, MT, RS, MG, etc.)** | Editais e listas de contemplados | Páginas específicas + captcha leve; Playwright com tratamento |
| **Editais municipais** (prefeituras) | Editais locais (ex.: Cultura SP, Rio, BH, Recife) | Scraping monitorado + curadoria manual inicial |
| **Mapa Cultural** (mapa.cultura.gov.br) | Agentes, espaços, eventos | API e relatórios; valioso para “match regional” |

### 2.3 Lusófonas (Portugal)

| Fonte | Conteúdo | Acesso |
|---|---|---|
| **Portugal 2030** | Avisos e concursos | `portugal2030.pt` (RSS/CSV quando disponível) |
| **DGArtes** | Programas de apoio às artes | Site institucional + edital em PDF |
| **ICA** | Instituto do Cinema e Audiovisual | Editais + premiados |
| **ePortugal.gov** | Serviços públicos, oportunidades | Agregador |

### 2.4 Privadas e sociais (com consentimento)

| Fonte | Conteúdo | Acesso | Cuidado |
|---|---|---|---|
| **YouTube Data API** | Métricas de canal, vídeos | OAuth2 | Cota 10k unidades/dia; LGPD: só após consentimento |
| **Meta Graph API (Instagram/Facebook)** | Posts, métricas de página | Business Login | Revisão de App Meta; cuidado com páginas pessoais |
| **Spotify for Podcasters** | Métricas de podcast | OAuth2 | Apenas dados agregados |
| **TikTok for Developers** | Vídeos e métricas | OAuth2 | Restrições a menores de idade |
| **Google Trends (interesse)** | Tendências de busca por tema | API | Útil para popularidade de áreas |
| **Twitter/X API v2** | Tweets e métricas | Bearer token | Caro; avaliar caso a caso |

### 2.5 Acadêmicas e indicadores

| Fonte | Conteúdo | Uso |
|---|---|---|
| **IBGE (SIDRA)** | População, IDH, PIB municipal, perfil etário | Match por município, dimensionamento de público |
| **IPEAData** | Indicadores socioeconômicos, cultura | Cruzamento para impacto |
| **INEP / Censo Escolar** | Escolas, matrículas | Match com projetos educacionais |
| **DataSUS / CNES** | Saúde (eventual) | Match com projetos sociais |
| **OpenAlex / Crossref** | Produção acadêmica/cultural | Match por área/tema |
| **DBpedia / Wikidata** | Conhecimento aberto | Enriquecimento de entidades |

### 2.6 Fontes “inusitadas” recomendadas

- **Diário Oficial da União (DOU)** — `in.gov.br`: editais, portarias, nomeações. **Web crawler com Playwright + NLP para classificar “cultura”**.
- **Senado/Câmara dos Deputados** — APIs abertas de proposições: mapear projetos de lei sobre cultura.
- **CGU/Painel de Convênios** — `painel.cgu.gov.br`: cruzar convênios culturais por município.
- **CVM** — empresas de capital aberto com obrigação de investir em cultura (Lei Rouanet) — *ranking de incentivadores*.
- **CARTUM (Caravana)** — caravanas culturais: dados geográficos valiosos.
- **MapBiomas** — uso do solo, áreas rurais: impacto cultural territorial.
- **OpenStreetMap** — *geocoding* livre; evita custo Google.
- **OpenAlex/ORCID** — mapear pesquisadores/artistas.
- **Wikimedia Commons** — *assets* públicos (mídia) com licença clara.
- **OpenAQ / INMET** — qualidade do ar/clima: impacto em eventos externos.

### 2.7 Privadas internas (do próprio cliente)

| Fonte | Conteúdo | Ingestão |
|---|---|---|
| **Planilhas** (Excel/CSV) | Histórico de projetos, planilhas orçamentárias | Upload com mapeamento + validação |
| **PDFs** (contratos, editais) | Documentos legais | Upload + IA multimodal |
| **Vídeos e áudios** | Mídia do projeto | Upload + IA multimodal |
| **Integrações ERP** | Financeiro | Conector via SFTP/API |
| **Open Finance (futuro)** | Pagamentos, contas | Open Finance Brasil |

---

## 3. Padrão de conector

Cada conector implementa a interface:

```ts
interface Connector {
  id: string;             // 'salic', 'transferegov', ...
  source: string;         // URL base
  schedule: string;       // cron
  fetch(params): AsyncIterable<RawRecord>;  // paginação + rate limit
  transform(record): SilverRecord;
  upsert(silver): Promise<void>;
  healthCheck(): Promise<Health>;
}
```

- Implementação em **Node 20 + TypeScript** (Fastify para *healthchecks*).
- Worker executando em **Azure Functions** (timer) ou **Container Apps Job**.
- Estado persistido em Postgres (`ingestion_run`, `ingestion_state`).
- DLQ no Service Bus para registros malformados.

### 3.1 Exemplo: SALIC

- **Endpoint paginado**: `/api/projeto?limit=100&offset=0`, header `X-Total-Count`.
- **Campos principais**: `pronac`, `cgccpf`, `nome`, `area`, `segmento`, `situacao`, `valor_solicitado`, `valor_aprovado`, `valor_captado`, `data_inicio`, `data_termino`, `uf`, `municipio`.
- **Job**: incremental por `updated_at` desde o último checkpoint; full *snapshot* semanal.
- **Silver**: deduplicação por `pronac`, normalização de UF/Município (IBGE), padronização monetária.
- **Gold**: dimensões e fatos descritos em `03-arquitetura-dados.md`.

### 3.2 Exemplo: scraping responsável de editais

- Lista de URLs curada por humano inicialmente.
- Playwright em modo `headless` com `User-Agent` próprio.
- Respeitar `robots.txt` e frequência (≥ 1 req/s).
- *Diff* HTML para detectar mudanças; aciona Content Understanding quando detecta novo PDF.
- Logs em `audit_log` (origem, URL, hash, decisão).

---

## 4. Catálogo de dados (Purview)

| Ativo | Tipo | Owner | Classificação | Retenção |
|---|---|---|---|---|
| `bronze/salic/projeto` | Parquet | Dados | Pública | 5 anos |
| `bronze/transferegov/aviso` | Parquet | Dados | Pública | 5 anos |
| `bronze/youtube/canal` | JSON | Dados | Confidencial | 2 anos |
| `bronze/manual/upload` | PDF | Proponente | Restrito (LGPD) | 10 anos |
| `silver/notices` | Parquet | Dados | Pública | 5 anos |
| `gold/fact_projeto_captacao` | Tabela | Analytics | Pública | 10 anos |
| `gold/fact_ia_consumo` | Tabela | Plataforma | Restrita | 2 anos |
| `app/cults/projeto` | Postgres | Plataforma | Confidencial | enquanto tenant ativo + 5 anos |

---

## 5. Qualidade e observabilidade

- **Great Expectations** (ou Microsoft Fabric Data Quality) em transformações Silver→Gold.
- Métricas por conector: total lido, válidos, inválidos, duração, próximo *checkpoint*.
- Alertas: erro > 5% ou tempo > 2x média histórica.

---

## 6. Governança e LGPD

- **DPIA** registra base legal (ex.: interesse público) para dados públicos.
- Para dados de redes sociais, **consentimento explícito** + **opt-out** por usuário.
- **Retenção** por tipo (ver tabela); *jobs* de purga automáticos.
- **Direito ao esquecimento**: endpoint `/api/v1/me/data` exporta e/ou exclui dados pessoais sob demanda.

---

## 7. Conectores “especiais” — esqueleto de exemplo

### 7.1 DOU (Diário Oficial)

- Página: `in.gov.br/web/dou/-/secao-1` (HTML).
- 1 job/dia; baixa 30 últimas páginas.
- Filtra termos: “cultura”, “MinC”, “Rouanet”, “PNAB”, “Audiovisual”, “Lei Aldir Blanc”.
- Marca resultados relevantes e armazena PDF original + metadados (data, seção, página).
- Envia para `notice.reading.requested` quando há PDF.

### 7.2 Mapa Cultural

- API: `api.mapa.cultura.gov.br` (varia por estado).
- Sincronização semanal: agentes, espaços, eventos.
- Cruza com `project.municipio` para sugerir conexões.

### 7.3 OpenAlex

- Endpoint: `api.openalex.org/works?search=...`.
- Enriquecimento: áreas, autores, citações.
- Cruza com `project.area` para recomendar referências em pareceres.

---

## 8. Frequência de atualização

| Camada | Frequência | Latência alvo |
|---|---|---|
| Bronze | Diária (SALIC, TransfereGov, gov.br), semanal (MapBiomas), por evento (DOU, PNAB) | < 24h |
| Silver | Imediatamente após Bronze | < 1h |
| Gold | Noturna (02:00 BRT) | < 8h |

---

## 9. Próximos passos

1. Selecionar 3 fontes para o MVP: **SALIC** (API), **gov.br Cultura** (manual+scraping), **PNAB/Aldir Blanc** (evento).
2. Construir `cult.ingestion` (Node + TypeScript) com interface padronizada.
3. Criar conta no **Microsoft Purview** e configurar *scans* automáticos.
4. Adicionar **Diário Oficial** como fonte *inusitada* já no MVP — alto valor de frescor.