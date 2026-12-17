# Cultiva Studio: plano técnico da versão 1

> Objetivo da v1: reduzir o tempo de **escolha, corte e separação** do material bruto, para vídeos longos e para shorts/reels.
> Cor, música, transições, textos e exportação final continuam no CapCut.

---

## 1. Escopo

### Entra na v1
1. **Ideias**: tudo começa aqui. Uma ideia gera um vídeo longo, um ou mais shorts, ou os dois.
2. **Vídeos** (longo ou short), ligados a uma ideia, com **roteiro** dividido em blocos (hook, desenvolvimento, CTA, finalização). O roteiro pode ser **escrito à mão** ou **gerado pela IA** e depois editado (ver seção 6.1).
3. **Importação** de uma pasta de gravação: leitura dos arquivos, versão leve (proxy), miniaturas e áudio.
4. **Transcrição local** com Whisper na GPU (RTX 3050). Separação automática entre **clipe com fala** e **clipe sem fala**.
5. **Decupagem por texto**: apagar palavras ou frases corta o vídeo. Silêncios e repetições são detectados e marcados automaticamente.
6. **Sequência**: arrastar os trechos na ordem, com marcador dos **primeiros 30 s**.
7. **Shorts**:
   - a IA sugere trechos autocontidos a partir da transcrição (só texto, barato);
   - corte vertical 9:16 com ajuste do enquadramento;
   - shorts derivados do longo ou gravados especificamente para short.
8. **Exportação** para o CapCut: clipes numerados na ordem, com volume normalizado (opcional) e SRT aproximado.

### Fica para depois (v2+)
- B-roll por cima da narração (o modelo de dados já fica preparado)
- Biblioteca de músicas
- Ideias e roteiro gerados por IA
- Pesquisa do lugar
- Thumbs
- Título, descrição e capítulos
- Upload no YouTube
- Métricas ligadas a `YoutubeVideo`
- Exportação de XML para o DaVinci Resolve

---

## 2. Arquitetura

```
┌────────────────────────┐        HTTPS         ┌──────────────────────────┐
│ Angular (cultiva-web)  │ ───────────────────▶ │ Cultiva.API (.NET 10)    │
│ /studio/...            │                      │ hospedada (site4now)     │
│                        │                      │ SQL Server               │
│  <video> e miniaturas  │                      └────────────▲─────────────┘
│        │               │                                   │ HTTPS (pull de tarefas,
│        │ http://localhost:5180                             │ envio de resultados)
│        ▼               │                      ┌────────────┴─────────────┐
│  ┌──────────────────────────────────────────▶ │ Cultiva.Studio.Agente    │
└──┤ (mesmo PC)                                 │ .NET 10 Worker, no PC    │
   └─────────────────────────────────────────── │ FFmpeg + Whisper.net/CUDA│
                                                │ lê e grava nas pastas    │
                                                │ locais dos vídeos        │
                                                └──────────────────────────┘
```

**Por que existe um agente local**
- A API roda em hospedagem compartilhada: não tem GPU, não tem FFmpeg e não enxerga o disco do PC.
- Os vídeos brutos ocupam dezenas de GB. Eles **nunca saem do PC**.
- Para a API vão só metadados, transcrições e decisões de corte (poucos KB).

**Comunicação**
- **Agente → API (pull):** a cada 3 s o agente pergunta se há tarefa pendente. Como só faz chamadas de saída, não precisa abrir porta nem mexer em firewall. Ele se autentica com um *token de agente* gerado na tela de configuração do Studio.
- **Navegador → Agente:** o player e as miniaturas carregam de `http://localhost:5180`. Navegadores aceitam `localhost` mesmo a partir de uma página HTTPS. O agente precisa:
  - responder CORS liberando a origem do Cultiva;
  - enviar `Access-Control-Allow-Private-Network: true` (exigência do Chrome para páginas públicas acessarem a rede local);
  - suportar `Range`, para o vídeo poder ser adiantado e voltado.
- O Angular mostra um indicador **"Agente: conectado / desligado"**: faz ping em `localhost:5180/saude` e consulta a API para ver o último sinal do agente.

**Início automático: você não precisa iniciar o agente**
- O agente **inicia junto com o Windows**, sem janela, e fica como **ícone perto do relógio**.
- O início automático é registrado em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` pelo próprio agente, com a opção *Iniciar com o Windows* marcada por padrão no menu do ícone.
- Como é um processo do usuário (e não um serviço do Windows), ele tem acesso às mesmas pastas e unidades que você, inclusive HD externo e pendrive, e pode abrir o Explorer.
- **Instância única:** se já estiver rodando, uma segunda execução só mostra o ícone.
- **Menu do ícone:**
  - status (Conectado / Sem conexão / Processando "Transcrevendo 12 de 40");
  - Abrir Cultiva Studio;
  - Pausar tarefas;
  - Iniciar com o Windows ✓;
  - Ver log;
  - Sair.
- Uma notificação do Windows avisa quando uma tarefa longa termina ("Transcrição concluída: São Benedito", "Exportação pronta").
- **Ligado à toa, quase não gasta:** só consulta a fila a cada 3 s (passa para 15 s após 10 min sem tarefa). GPU e CPU só trabalham durante uma tarefa.
- **Primeira configuração:** na primeira vez, o ícone abre uma janela pedindo o *token do agente*, copiado da tela `/studio/configuracao`. O token fica salvo protegido com DPAPI do Windows.

**Quando o agente é necessário**

| Etapa | Agente |
|---|---|
| Ideias, vídeos, roteiro (manual ou IA), sugestão de shorts | Não precisa (funciona de qualquer lugar, até pelo celular) |
| Importar, transcrever, decupar/sequência (player), exportar, limpar | Precisa, no PC onde estão os vídeos |

**Se o agente estiver desligado**
- Abrir a decupagem ou clicar em *Importar pasta* mostra o aviso "Agente do Studio desligado: inicie-o no seu PC", com quanto tempo faz o último sinal.
- As tarefas **ficam na fila** e começam sozinhas quando o agente voltar.

**Instalação:** o agente é publicado como executável único (`dotnet publish -r win-x64 --self-contained -p:PublishSingleFile=true`) em `%LOCALAPPDATA%\CultivaStudio\`, junto com `ffmpeg.exe` e o modelo do Whisper. Um script `deploy/instalar-agente-studio.ps1` copia os arquivos, baixa o modelo se faltar e registra o início automático.

**Launcher:** o `Cultiva.Launcher` ganha só um botão *Agente do Studio* **de reserva**, para iniciar ou reiniciar manualmente durante o desenvolvimento. No uso normal não é preciso.

---

## 3. Agente local: `src/backend/Cultiva.Studio.Agente`

**Tipo de projeto:** aplicativo .NET 10 para Windows (`net10.0-windows`, WinForms só para o `NotifyIcon` do ícone perto do relógio), hospedando um `BackgroundService` para a fila e uma API mínima (Kestrel em `localhost:5180`).

**Dependências**

| Item | Uso |
|---|---|
| `ffmpeg.exe` / `ffprobe.exe` (build gyan.dev, caminho em `appsettings`) | Leitura de metadados, proxy, miniaturas, áudio, renderização |
| `Whisper.net` + `Whisper.net.Runtime.Cuda` | Transcrição na GPU, sem Python |
| Modelo `ggml-large-v3-turbo` (q5_0, ~550 MB) | Cabe nos 4 GB da RTX 3050 |

**Plano B:** se a marcação de tempo por palavra do Whisper.net ficar imprecisa, trocar por faster-whisper (Python) chamado via linha de comando. A interface `ITranscritor` isola essa escolha.

**Tarefas que o agente executa**

| Tarefa | O que faz |
|---|---|
| `Importar` | Varre a pasta (mp4/mov/m4v/mts/m2ts/avi/mkv, inclusive subpastas) e roda os passos abaixo; na mesma tarefa transcreve os clipes que ainda não têm transcrição. |
| `Transcrever` | Reservado. Hoje a transcrição faz parte do `Importar` ("Transcrever tudo de novo" usa `Importar` com `retranscrever`). |
| `Exportar` | Renderiza a sequência de um vídeo (ver seção 7). |
| `Limpar` | Apaga proxies e exportações de um vídeo já publicado. |

Passos da importação, para cada arquivo:
1. `ffprobe`: duração, resolução, fps, orientação, data de criação.
2. Proxy 540p em H.264 via NVENC (~3% do tamanho original), em `<pasta>\_studio\proxy\`.
3. Capa (um quadro em 320 px). O sprite de miniaturas ficou de fora: a transcrição clicável já cumpre o papel de navegar no clipe.
4. Áudio WAV 16 kHz mono para o Whisper, temporário.
5. Registra cada arquivo na API como `StudioClipe` (antes do proxy, para a lista aparecer cedo).

Whisper.net 1.9.1 (`Whisper.net.Runtime.Cuda.Windows`): `SplitOnWord()` + `WithMaxSegmentLength(1)` devolve uma palavra por segmento. A CUDA precisa do `cublas64_13.dll` (CUDA Toolkit 13); sem ele roda na CPU. O NVENC é testado codificando um quadro; sem ele usa `libx264`.

**Endpoints locais**
- `GET /saude`
- `GET /proxy/{clipeId}` (com Range)
- `GET /capa/{clipeId}`
- `POST /abrir-pasta` (abre o Explorer, só em pastas que o agente conhece)
- `GET /pastas?raiz=` (navegador de pastas na tela de gravações)

As rotas que mexem no PC exigem `Origin` da lista `OrigensPermitidas`; o Angular chama o agente **sem** os interceptores, para o token de login nunca ir ao localhost. O índice `clipeId → arquivos` fica em `%LOCALAPPDATA%\CultivaStudio\indice.json`.

**Onde ficam os arquivos:** tudo o que o agente gera vai para `<pasta da gravação>\_studio\`. Os originais **nunca são alterados**.

---

## 4. Modelo de dados (SQL Server / EF Core)

Seguem os padrões atuais: herdam de `BaseEntity` (Id Guid, DtCriacao, DtAtualizacao, Ativo), têm `UsuarioId` e uma configuração em `Infrastructure/Data/Context/Studio/`.

```
StudioIdeia 1──* StudioVideo
StudioIdeia 1──* StudioGravacao 1──* StudioClipe 1──* StudioTrecho
StudioVideo 1──* StudioSequenciaItem *──1 StudioClipe
StudioVideo 0..1── StudioVideo (VideoOrigem: short derivado do longo)
StudioTarefa (fila do agente)
StudioAgente (token e último sinal)
```

### StudioIdeia
| Campo | Tipo | Obs. |
|---|---|---|
| Titulo | nvarchar(200) | |
| Descricao | nvarchar(max) | |
| Local | nvarchar(200) | Texto livre, sem ligação obrigatória com Viagens |
| Formato | enum | Longo, Short, LongoEShorts |
| Status | enum | Ideia, Aprovada, EmProducao, Publicada, Arquivada |
| Prioridade | tinyint | 1–5 |
| Tags | nvarchar(500) | Separadas por vírgula |
| Notas | nvarchar(max) | |

### StudioVideo
| Campo | Tipo | Obs. |
|---|---|---|
| IdeiaId | FK | Obrigatório: nenhum vídeo existe sem ideia |
| Tipo | enum | Longo, Short |
| VideoOrigemId | FK? | Short cortado de um longo |
| Titulo | nvarchar(200) | Título de trabalho |
| Status | enum | Planejamento, Gravado, Decupagem, Exportado, Publicado |
| RoteiroHook / RoteiroDesenvolvimento / RoteiroCta / RoteiroFinalizacao / RoteiroNotas | nvarchar(max) | Blocos do roteiro (manual ou vindos da IA, sempre editáveis) |
| RoteiroGeradoPorIa | bit | Indica se algum bloco veio da IA |
| RoteiroInstrucoes | nvarchar(2000) | O que você pediu na última geração (ex.: "falar da lenda do sino") |
| DataGravacao | date? | |
| Proporcao | enum | Horizontal16x9, Vertical9x16 |
| NormalizarVolume | bit | Padrão: true |
| YoutubeVideoId | FK? | Para a v2 (métricas) |

### StudioGravacao
A pasta importada. Fica ligada à **ideia**, porque o mesmo material serve o longo e os shorts.

| Campo | Tipo |
|---|---|
| IdeiaId | FK |
| CaminhoPasta | nvarchar(500) |
| Status | enum: Pendente, Importando, Transcrevendo, Pronta, Erro |
| TotalClipes / DuracaoTotalSeg | int |

### StudioClipe
| Campo | Tipo | Obs. |
|---|---|---|
| GravacaoId | FK | |
| NomeArquivo / CaminhoRelativo | nvarchar | |
| DuracaoSeg | decimal(10,3) | |
| Largura, Altura, Fps, Rotacao | int / decimal | |
| DtGravacao | datetime2? | Usada para ordenar na ordem em que foi gravado |
| Classificacao | enum | Fala, SemFala, Descartado (automática, pode ser trocada) |
| ProporcaoFala | decimal(5,2) | % do tempo com voz |
| Nota | tinyint? | Estrelas 1–5 |
| Observacao | nvarchar(500) | |
| StatusProcessamento | enum | |
| PalavrasJson | nvarchar(max) | `[{"t":"igreja","i":12.34,"f":12.71,"p":0.94}, ...]`: as palavras com tempo, que alimentam o editor por texto |

### StudioTrecho
Um segmento ou frase da transcrição, usado na detecção de repetições e na sugestão de shorts.

| Campo | Tipo |
|---|---|
| ClipeId | FK |
| Inicio / Fim | decimal(10,3) |
| Texto | nvarchar(1000) |
| GrupoRepeticao | int? (trechos com o mesmo número são tentativas da mesma fala) |
| MelhorDoGrupo | bit |

### StudioSequenciaItem
| Campo | Tipo | Obs. |
|---|---|---|
| VideoId | FK | |
| ClipeId | FK | |
| Ordem | int | |
| Inicio / Fim | decimal(10,3) | Janela do clipe usada |
| CortesJson | nvarchar(max) | `[[13.10,14.02],[20.5,21.0]]`: intervalos removidos dentro da janela (silêncios e palavras apagadas) |
| Papel | enum | Hook, Corpo, Transicao, Finalizacao |
| EnquadramentoX | decimal(4,3)? | Shorts: centro horizontal do corte 9:16 (0 = esquerda, 1 = direita) |
| Rotulo | nvarchar(60) | Vai para o nome do arquivo exportado |
| *(v2)* ItemPaiId | FK? | Para B-roll por cima de outro item |

### StudioTarefa (fila do agente)
| Campo | Tipo |
|---|---|
| Tipo | enum: Importar, Transcrever, Exportar, Limpar |
| ReferenciaId | Guid (gravação ou vídeo) |
| ParametrosJson | nvarchar(max) |
| Status | enum: Pendente, EmExecucao, Concluida, Erro |
| Progresso | tinyint (0–100) |
| Mensagem | nvarchar(max) |
| DtInicio / DtFim | datetime2? |

### StudioAgente (implementado como campos de `StudioConfiguracao`, uma linha por usuário)
| Campo | Tipo |
|---|---|
| TokenHash | SHA-256 em hexadecimal (o token é aleatório e longo, então não precisa de BCrypt; a comparação fica barata a cada 3 s) |
| NomeMaquina | nvarchar(100) |
| UltimoSinal | datetime2 |
| Versao | nvarchar(20) |

**Migration:** `InclusaoTabelasStudio`.

---

## 5. Backend (Cultiva.API)

**Estrutura** (mesmo padrão de Viagens):

```
Domain/Entities/Studio/*.cs
Infrastructure/Data/Context/Studio/*Configuration.cs
Application/DTOs/Studio/*.cs
Application/Services/Studio/
    StudioIdeiaService.cs
    StudioVideoService.cs          (vídeo, roteiro, sequência)
    StudioGravacaoService.cs       (gravações, clipes, trechos)
    StudioDecupagemService.cs      (silêncios, repetições, cortes)
    StudioIaService.cs             (sugestão de shorts, usando o OpenAiClient)
    StudioAgenteService.cs         (fila e token)
Controllers/Studio/
    StudioIdeiaController.cs
    StudioVideoController.cs
    StudioGravacaoController.cs
    StudioAgenteController.cs      (autenticado pelo token de agente, não pelo JWT do usuário)
```

**Endpoints principais**

| Método | Rota | Uso |
|---|---|---|
| GET/POST/PUT/DELETE | `/studio/ideias` | CRUD de ideias (filtros por status e tag) |
| POST | `/studio/ideias/{id}/videos` | Cria um vídeo longo ou short a partir da ideia |
| GET/PUT | `/studio/videos/{id}` | Vídeo e roteiro |
| POST | `/studio/videos/{id}/roteiro/gerar` | `{instrucoes, blocos[]}`: IA gera o roteiro completo ou só os blocos pedidos. **Não grava**: devolve uma proposta |
| POST | `/studio/videos/{id}/roteiro/revisar` | IA revisa o texto que você escreveu (ritmo, hook, CTA). Devolve uma proposta |
| GET/PUT | `/studio/configuracao/roteiro` | Instruções fixas do canal usadas em toda geração |
| POST | `/studio/ideias/{id}/gravacoes` | `{caminhoPasta}`: cria a gravação e a tarefa `Importar` |
| GET | `/studio/gravacoes/{id}/clipes` | Lista de clipes com classificação e status |
| GET | `/studio/clipes/{id}` | Clipe com as palavras e os trechos |
| PUT | `/studio/clipes/{id}` | Classificação, nota, observação |
| GET/PUT | `/studio/videos/{id}/sequencia` | Lê ou salva a sequência inteira (lista ordenada) |
| POST | `/studio/videos/{id}/sequencia/auto-limpar` | Aplica cortes de silêncio e repetição nos itens |
| POST | `/studio/videos/{id}/sugerir-shorts` | IA sugere trechos a partir da transcrição do longo |
| POST | `/studio/videos/{id}/exportar` | Cria a tarefa `Exportar` |
| GET | `/studio/tarefas?referenciaId=` | Progresso (o Angular consulta a cada 2 s) |
| POST | `/studio/agente/token` | Gera ou regenera o token do agente (usuário logado) |
| GET | `/studio/agente/proxima-tarefa` | **Agente**: pega e trava a próxima tarefa pendente |
| POST | `/studio/agente/tarefas/{id}/progresso` | **Agente**: progresso e mensagem |
| POST | `/studio/agente/tarefas/{id}/concluir` | **Agente**: resultado (clipes, palavras, trechos) |
| POST | `/studio/agente/sinal` | **Agente**: sinal de vida |

**Limite de tamanho:** a transcrição de 1 h tem ~10 mil palavras, cerca de 600 KB de JSON. O agente envia **um clipe por requisição**.

---

## 6. Regras de decupagem (`StudioDecupagemService`)

Tudo roda sobre o `PalavrasJson`, sem custo de IA.

**Silêncio**
- Um intervalo entre duas palavras maior que `LimiarSilencio` (padrão 0,6 s) vira corte.
- Fica uma margem (`Respiro`, padrão 0,15 s) de cada lado para a fala não sair "picotada".
- Os limiares podem ser ajustados por vídeo e o resultado aparece na hora.

**Repetição**
1. Normaliza o texto de cada trecho: minúsculas, sem acento, sem pontuação, sem palavras de enchimento ("é", "então", "tipo", "né").
2. Compara cada trecho com os seguintes dentro de uma janela de 90 s de gravação, inclusive entre clipes consecutivos.
3. Similaridade alta (Jaccard de palavras ≥ 0,6, ou o início igual nas primeiras 4 palavras) entra no mesmo `GrupoRepeticao`.
4. **Fica marcada a última tentativa do grupo** (`MelhorDoGrupo`). As anteriores viram sugestão de corte.
5. Começos interrompidos ("a igreja foi... a igreja foi construída") são tratados como caso especial: o trecho curto que é prefixo do seguinte é cortado.

**Classificação de fala**
- `ProporcaoFala = soma da duração das palavras com confiança ≥ 0,5 ÷ duração do clipe`.
- Até 15% vira `SemFala` (candidato a B-roll ou transição). Acima disso, `Fala`.
- Vozes de outras pessoas ao fundo podem confundir: por isso a classificação é sempre editável.

### 6.1 Roteiro: manual ou pela IA (`StudioIaService`)

Os dois caminhos usam os mesmos campos. Dá para misturar: escrever o desenvolvimento à mão e pedir só o hook e o CTA para a IA.

**Manual:** você digita ou cola o texto em cada bloco. Nada de IA.

**Gerar pela IA**
- **Entrada:**
  - título, descrição, local e notas da ideia;
  - tipo do vídeo (longo ou short);
  - o que já estiver escrito nos blocos (a IA respeita e completa);
  - suas instruções do momento (ex.: "falar da lenda do sino, tom leve");
  - as **instruções fixas do canal**, editáveis em Configuração.
- **Saída (JSON):**
  - **Hook:** 3 opções para os primeiros 30 s (longo) ou 3 s (short);
  - **Desenvolvimento:** em tópicos, na ordem de gravação sugerida;
  - **CTA:** 3 opções, naturais e engraçadas, com o momento sugerido para entrar;
  - **Finalização:** 1 ou 2 opções;
  - **Lista de cenas:** o que gravar em cada bloco, incluindo B-rolls necessários.
- **Revisar o meu texto:** a IA lê o que você escreveu e sugere melhorias, sem reescrever tudo.

**Instruções fixas do canal** (padrão, editável): tom de conversa e bem-humorado; hook com curiosidade ou contraste em vez de "olá pessoal"; CTA dentro da narrativa, nunca no começo; finalização que puxa o próximo vídeo.

**Regra de segurança:** a IA **nunca sobrescreve** o que você escreveu. O resultado aparece como proposta, num painel ao lado, e você clica em *Usar* em cada bloco ou opção. *Usar* substitui o bloco, e `Ctrl+Z` desfaz enquanto não salvar.

**Custo:** só texto, uma chamada por geração. É a mesma integração (`OpenAiClient.GerarJsonAsync`) já usada em Viagens.

### 6.2 Sugestão de shorts (`StudioIaService`, usa o `OpenAiClient` existente)
- Envia a transcrição com tempos, só texto, junto com a instrução: *"encontre de 3 a 5 trechos de 20 a 60 s que se sustentem sozinhos, com gancho forte nos 3 primeiros segundos"*.
- Recebe em JSON: `[{clipeId, inicio, fim, gancho, motivo}]`.
- Cada sugestão aceita cria um `StudioVideo` do tipo Short, com `VideoOrigemId` apontando para o longo e a sequência já preenchida.

---

## 7. Exportação para o CapCut (agente)

**Destino:** `<pasta da gravação>\_studio\export\<titulo-do-video>\`

Para cada `StudioSequenciaItem`:
1. Calcula os intervalos mantidos: a janela `[Inicio, Fim]` menos os `CortesJson`. Os cortes são **exatos ao quadro**, então o vídeo é recodificado.
2. Monta um único comando FFmpeg com `trim` e `atrim` para cada intervalo, depois `concat`.
3. Aplica `loudnorm=I=-14:TP=-1.5:LRA=11` se `NormalizarVolume` estiver ligado (uma passada; duas passadas ficam para a v1.1 se o volume variar demais).
4. Nos shorts com proporção 9:16 a partir de material horizontal, aplica `crop=ih*9/16:ih:x` usando o `EnquadramentoX` e depois `scale=1080:1920`.
5. Codifica com `h264_nvenc -preset p5 -cq 19` e áudio AAC 320k, mantendo resolução e fps originais (no short, 1080×1920).
6. Nome do arquivo: `{ordem:00}_{papel}_{rotulo}.mp4`, por exemplo `01_hook_chegada.mp4` ou `02_corpo_historia-igreja.mp4`.

Junto com os clipes saem:
- `montagem.txt`: a lista na ordem, com duração de cada clipe, duração total e onde terminam os primeiros 30 s;
- `legenda-aproximada.srt`: as palavras mantidas, com os tempos recalculados para a sequência. Serve como ponto de partida para a skill de metadados. O SRT definitivo vem do vídeo final.

**No CapCut:** importar a pasta, selecionar tudo e arrastar. Os clipes entram em ordem pelo nome. Depois é só aplicar o ajuste de cor salvo, música e acabamento.

---

## 8. Frontend (cultiva-web)

**Rotas** (`features/studio/studio.routes.ts`, registrada como `path: 'studio'` no `app.routes.ts` e com item novo no menu do `shell`):

| Rota | Tela |
|---|---|
| `/studio` | **Ideias**: Kanban por status (Ideia → Aprovada → Em produção → Publicada) e alternância para lista. Criação rápida. |
| `/studio/ideias/:id` | **Ideia**: dados, vídeos (longo e shorts) com status, gravações importadas e o botão *Importar pasta*, que abre um campo para colar o caminho. |
| `/studio/videos/:id` | **Vídeo**: abas Roteiro / Decupagem / Sequência / Exportar |
| `/studio/configuracao` | Token do agente, limiares padrão de silêncio e repetição, status do agente, instruções fixas do canal para o roteiro |

**Aba Roteiro**
- Quatro blocos de texto (Hook, Desenvolvimento, CTA, Finalização) e um de notas. Cada bloco tem um contador de tempo de fala estimado (~150 palavras por minuto).
- Botões:
  - **Gerar com IA:** abre um campo de instruções e caixas para escolher quais blocos gerar (todos marcados por padrão).
  - **Revisar meu texto**
- **Painel de proposta**, à direita: as opções que a IA devolveu, cada uma com *Usar*. Para hook e CTA, as 3 opções aparecem lado a lado.
- **Lista de cenas** gerada: checklist simples, para conferir no celular durante a gravação.

**Aba Decupagem** (a tela principal)
- **Esquerda:** lista de clipes com miniatura, duração, selo Fala/SemFala, estrelas e filtros.
- **Centro:** player (proxy vindo do agente), com Entrada/Saída (atalhos I, O, A, Espaço).
- **Direita:** transcrição do clipe em palavras clicáveis:
  - clicar numa palavra leva o player até ela;
  - selecionar palavras e apertar `Delete` corta, e elas aparecem riscadas; `Ctrl+Z` desfaz;
  - silêncios aparecem como `·· 1,2 s ··`, já riscados quando o corte automático está ligado;
  - repetições aparecem agrupadas com uma borda colorida, a tentativa escolhida em destaque e um clique para trocar;
  - botão **"Adicionar à sequência"**, para o clipe inteiro ou só a seleção.
- **A pré-visualização pula os cortes:** no `timeupdate`, se o player cair dentro de um corte, salta para o fim dele. Assim você ouve o resultado sem renderizar nada.

**Aba Sequência**
- Lista arrastável com o Angular CDK DragDrop.
- Cada item mostra miniatura, papel (Hook/Corpo/Transição/Finalização), rótulo e duração depois dos cortes.
- Uma régua mostra o tempo acumulado, com uma **faixa destacada nos primeiros 30 s**.
- Botão "Tocar sequência": toca os itens em ordem, pulando os cortes.
- **Nos shorts:** pré-visualização 9:16 com um controle deslizante para ajustar o enquadramento de cada item.
- **No longo:** botão "Sugerir shorts", que abre os cards da IA com *Aceitar* ou *Descartar*.

**Aba Exportar**
- Opções: normalizar volume e gerar SRT.
- Barra de progresso da tarefa e botão "Abrir pasta", que chama o agente.

**Serviços:**
- `core/services/studio.service.ts`: chamadas à API.
- `core/services/studio-agente.service.ts`: URLs do localhost e ping.
- Modelos em `core/models/studio.model.ts`.
- Visual com os componentes de `shared/ui/cv-ui.ts`, que já existem.

---

## 9. Ordem de implementação

| # | Entrega | Resultado visível |
|---|---|---|
| 1 | Entidades, configurações, migration e CRUD de Ideia e Vídeo (API e telas) | Cadastrar ideias e criar vídeos longos e shorts |
| 1b | Aba Roteiro: blocos manuais, gerar com IA, revisar texto, instruções do canal, lista de cenas | Roteiro pronto antes de gravar, escrito à mão ou pela IA |
| 2 | Projeto do agente: ícone perto do relógio, início automático com o Windows, token, fila, sinal, script de instalação, indicador no Angular, botão de reserva no Launcher | Agente liga sozinho com o PC e aparece como "conectado" no site publicado |
| 3 | Importação: ffprobe, proxy NVENC, capa, registro dos clipes | Clipes aparecem com miniatura e tocam no player |
| 4 | Transcrição com Whisper.net/CUDA e classificação Fala/SemFala | Transcrição clicável ao lado do vídeo |
| 5 | Editor por texto, silêncios e repetições, pré-visualização pulando cortes | **Decupagem funcionando**: o maior ganho de tempo |
| 6 | Sequência com arrastar, papéis, régua dos 30 s e tocar sequência | Montagem da ordem do vídeo |
| 7 | Exportação: clipes numerados, loudnorm, montagem.txt, SRT | **Primeiro vídeo indo para o CapCut** |
| 8 | Shorts: sugestão por IA, crop 9:16 com enquadramento, exportação vertical | Shorts saindo do mesmo material |

Cada etapa pode ser usada sozinha. Depois da etapa 5 já dá para decupar no Studio e anotar os tempos à mão no CapCut.

---

## 10. Riscos e decisões em aberto

| Ponto | Risco | Mitigação |
|---|---|---|
| Tempo por palavra do Whisper.net | Pode errar ±100 ms e cortar sílabas | `Respiro` de 0,15 s; plano B com faster-whisper; ajuste fino da borda no editor |
| Memória da GPU (4 GB) | large-v3-turbo + NVENC ao mesmo tempo | Fila do agente com uma tarefa pesada por vez |
| Chrome bloquear o acesso ao localhost | Política de *Private Network Access* | Cabeçalho `Access-Control-Allow-Private-Network`; se ainda bloquear, usar o Angular local (Launcher) para o Studio |
| Vídeos HEVC/10-bit do celular | Player do navegador não abre o original | Por isso o player usa sempre o proxy H.264 |
| VFR (taxa de quadros variável, comum em celular) | Áudio dessincronizar depois do corte | Exportar com `-fps_mode cfr` no fps original |
| Caminho da pasta digitado | Erro de digitação | Feito na v1: botão **Procurar** navega pelas pastas do PC via agente (`GET /pastas?raiz=`) |

**Espaço em disco:** proxies (~3%) + exportação (só o que foi usado, ~20–40%). O botão *Limpar* (tarefa `Limpar`) apaga os dois depois da publicação.

---

## 11. Situação da implementação (dez/2026)

Todas as etapas (1 a 8) estão escritas e compilando.

**Já testado:**
- Etapa 1, no navegador.
- Fases 2 a 8, com o agente de verdade rodando neste PC e conectado à API local: sinal, fila, cancelamento, CORS e origem, erro devolvido para a tela.
- Telas de Configuração, Gravações (inclusive o navegador de pastas), Decupagem (seleção por palavras, repetições), Sequência (cortes por palavra, cortar silêncios, arrastar, salvar) e Exportar.

**Falta testar com vídeo real**, depois de rodar `deploy\instalar-agente-studio.ps1` (baixa o FFmpeg e o modelo do Whisper):
- proxy;
- capa;
- transcrição na GPU;
- render da exportação;
- player.

**IA (roteiro e shorts):** usa o modelo de `OpenAI:ModeloExtracao` do `appsettings.json`.
