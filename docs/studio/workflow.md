# Studio: da ideia à publicação

O Studio é uma lista de tarefas por vídeo. Não edita, não copia e não altera arquivos.

## Como funciona

- Cada vídeo (`StudioProducao`) nasce de uma ideia e recebe uma cópia das etapas ligadas no modelo.
- Cada etapa (`StudioEtapa`) tem situação, lista de conferência e um campo de anotações.
- O modelo (`StudioEtapaModelo`) é de cada usuário e editado em **Studio > Etapas**. As etapas iniciais ficam em
  `StudioModelosPadrao.cs`. Mudar o modelo não altera vídeos já criados.

## No celular

Aparecem só os vídeos que faltam gravar e as etapas até a Gravação. O resto fica no computador.
A regra está em `studio-celular.ts` (telas) e em `GravacaoPendente` (API).

## IA

- Na tela, só a etapa de título e descrição usa IA (`StudioIaService`), com o estilo do canal, o prompt padrão
  dessa etapa (`StudioConfiguracao.PromptMetadados`, igual em todos os vídeos) e as anotações do vídeo, que valem mais.
  Os prompts e as instruções por etapa saíram da tela; a API e os dados continuam existindo.
- Título, descrição, capítulos, tags, hashtags e comentário fixado saem em uma única geração. O serviço confere as regras de
  capítulos do YouTube (começar em 00:00, pelo menos 3, com 10 s ou mais cada).

## Transcrição

1. A tela pede a transcrição de uma pasta ou de um arquivo (`StudioTarefa`, tipo `TranscreverAudio`).
2. O agente (`Cultiva.Studio.Agente`, versão 2.0.0 ou mais nova) busca a tarefa na API, transcreve com o Whisper no PC e envia as
   palavras com os tempos. Em uma pasta, vale o áudio mais recente (sem áudio, o vídeo mais recente).
3. A API monta os trechos de legenda e conclui a etapa.

Instalar ou atualizar o agente: `.\deploy\instalar-agente-studio.ps1`.
