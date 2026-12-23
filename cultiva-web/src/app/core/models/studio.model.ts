import { CvTone } from '../../shared/ui/cv-ui';

// Enums do backend (serializados como número)

export enum StudioFase {
  Planejamento = 1,
  Producao = 2,
  Thumbnail = 3,
  Publicacao = 4,
  PosPublicacao = 5,
}

export enum StudioEtapaTipo {
  Ideia = 1,
  Roteiro = 2,
  Gravacao = 3,
  Edicao = 4,
  Transcricao = 5,
  ThumbFotos = 6,
  ThumbConceito = 7,
  ThumbGeracao = 8,
  ThumbTexto = 9,
  ThumbExportar = 10,
  Metadados = 11,
  Publicar = 12,
  Shorts = 13,
  Divulgacao = 14,
  Resultados = 15,
  Personalizada = 99,
}

export enum StudioEtapaStatus {
  Pendente = 1,
  EmAndamento = 2,
  Concluida = 3,
  Pulada = 4,
}

export enum StudioTranscricaoStatus {
  Pendente = 1,
  Transcrevendo = 2,
  Pronta = 3,
  Erro = 4,
  Cancelada = 5,
}

export enum StudioTarefaStatus {
  Pendente = 1,
  EmExecucao = 2,
  Concluida = 3,
  Erro = 4,
  Cancelada = 5,
}

export interface FaseInfo {
  valor: StudioFase;
  texto: string;
  icone: string;
}

export const FASES: FaseInfo[] = [
  { valor: StudioFase.Planejamento, texto: 'Planejamento', icone: 'lightbulb' },
  { valor: StudioFase.Producao, texto: 'Produção', icone: 'videocam' },
  { valor: StudioFase.Thumbnail, texto: 'Thumbnail', icone: 'image' },
  { valor: StudioFase.Publicacao, texto: 'Publicação', icone: 'publish' },
  { valor: StudioFase.PosPublicacao, texto: 'Pós-publicação', icone: 'campaign' },
];

export const STATUS_ETAPA: Record<StudioEtapaStatus, { texto: string; tom: CvTone; icone: string }> = {
  [StudioEtapaStatus.Pendente]: { texto: 'A fazer', tom: 'neutral', icone: 'radio_button_unchecked' },
  [StudioEtapaStatus.EmAndamento]: { texto: 'Em andamento', tom: 'warning', icone: 'timelapse' },
  [StudioEtapaStatus.Concluida]: { texto: 'Concluída', tom: 'success', icone: 'check_circle' },
  [StudioEtapaStatus.Pulada]: { texto: 'Não se aplica', tom: 'neutral', icone: 'remove_circle_outline' },
};

// Vídeos ----------------------------------------------------------------------

export interface StudioProducaoDados {
  titulo: string;
  local: string | null;
  prioridade: number;
  /** aaaa-MM-dd */
  dataGravacao: string | null;
  /** aaaa-MM-dd */
  dataPublicacao: string | null;
}

export interface StudioProducaoCriar extends StudioProducaoDados {
  ideia: string | null;
}

export interface StudioProducaoAtualizar extends StudioProducaoDados {
  urlYoutube: string | null;
  arquivada: boolean;
}

export interface StudioProducaoResumo extends StudioProducaoAtualizar {
  id: string;
  dtCriacao: string;
  totalEtapas: number;
  etapasProntas: number;
  /** null = tudo pronto */
  etapaAtual: string | null;
  faseAtual: StudioFase | null;
  /** Ainda falta gravar: é o que aparece no celular */
  gravacaoPendente: boolean;
}

export interface StudioMetadados {
  titulo: string | null;
  descricao: string | null;
  capitulos: string | null;
  tags: string | null;
  hashtags: string | null;
  comentarioFixado: string | null;
}

export interface StudioMetadadosProposta {
  titulos: string[];
  descricao: string;
  capitulos: string;
  tags: string;
  hashtags: string;
  comentarioFixado: string;
  avisos: string[];
}

export interface StudioProducao extends StudioProducaoResumo {
  metadados: StudioMetadados;
  rodapeDescricao: string | null;
  /** Prompt padrão de título, descrição e capítulos (vale para todos os vídeos) */
  promptMetadados: string | null;
  etapas: StudioEtapa[];
  transcricao: StudioTranscricao | null;
}

// Etapas ----------------------------------------------------------------------

export interface StudioChecklistItem {
  texto: string;
  feito: boolean;
}

export interface StudioEtapaAtualizar {
  status: StudioEtapaStatus;
  instrucoes: string | null;
  conteudo: string | null;
  checklist: StudioChecklistItem[];
}

export interface StudioEtapa extends StudioEtapaAtualizar {
  id: string;
  /** null = etapa criada só neste vídeo */
  modeloId: string | null;
  tipo: StudioEtapaTipo;
  fase: StudioFase;
  ordem: number;
  nome: string;
  dtConclusao: string | null;
  dica: string | null;
  ferramentaNome: string | null;
  ferramentaUrl: string | null;
}

export interface StudioEtapaModelo {
  /** null = etapa nova */
  id: string | null;
  tipo: StudioEtapaTipo;
  fase: StudioFase;
  nome: string;
  dica: string | null;
  instrucoes: string | null;
  checklist: string | null;
  ferramentaNome: string | null;
  ferramentaUrl: string | null;
  ligada: boolean;
}

// Transcrição -----------------------------------------------------------------

export interface StudioSegmento {
  i: number;
  f: number;
  t: string;
}

export interface StudioTarefa {
  id: string;
  status: StudioTarefaStatus;
  progresso: number;
  mensagem: string | null;
  dtCriacao: string;
}

export interface StudioTranscricao {
  id: string;
  caminho: string;
  arquivo: string | null;
  status: StudioTranscricaoStatus;
  duracaoSeg: number;
  dtTranscricao: string | null;
  segmentos: StudioSegmento[];
  tarefa: StudioTarefa | null;
}

export function transcrevendo(t: StudioTranscricao | null): boolean {
  return t?.tarefa?.status === StudioTarefaStatus.Pendente || t?.tarefa?.status === StudioTarefaStatus.EmExecucao;
}

// Configuração e agente -------------------------------------------------------

export interface StudioAgenteStatus {
  conectado: boolean;
  ultimoSinal: string | null;
  nomeMaquina: string | null;
  versao: string | null;
}

export interface StudioConfiguracao {
  instrucoesCanal: string | null;
  rodapeDescricao: string | null;
  instrucoesPadrao: string;
  agenteTemToken: boolean;
  agenteTokenGeradoEm: string | null;
  agente: StudioAgenteStatus;
}

// Apoio -----------------------------------------------------------------------

/** O backend grava em UTC sem o "Z"; sem ele o DatePipe mostraria a hora errada. */
export function utc(data: string | null | undefined): string | null {
  if (!data) return null;
  return /[zZ]|[+-]\d{2}:\d{2}$/.test(data) ? data : `${data}Z`;
}

/** 135 -> "02:15"; 3735 -> "1:02:15" */
export function formatarTempo(segundos: number): string {
  const s = Math.floor(segundos);
  const doisDigitos = (n: number) => String(n).padStart(2, '0');
  const resto = `${doisDigitos(Math.floor(s / 60) % 60)}:${doisDigitos(s % 60)}`;
  return s >= 3600 ? `${Math.floor(s / 3600)}:${resto}` : resto;
}

/** Legenda no formato SRT, para enviar ao YouTube. */
export function gerarSrt(segmentos: StudioSegmento[]): string {
  const tempo = (seg: number) => {
    const ms = Math.round(seg * 1000);
    const p = (n: number, casas = 2) => String(n).padStart(casas, '0');
    return `${p(Math.floor(ms / 3_600_000))}:${p(Math.floor(ms / 60_000) % 60)}:${p(Math.floor(ms / 1000) % 60)},${p(ms % 1000, 3)}`;
  };
  return segmentos.map((s, k) => `${k + 1}\r\n${tempo(s.i)} --> ${tempo(s.f)}\r\n${s.t}\r\n`).join('\r\n');
}

/** Descrição completa, na ordem em que vai para o YouTube. */
export function montarDescricao(m: StudioMetadados, rodape: string | null): string {
  return [m.descricao, m.capitulos && `Capítulos:\n${m.capitulos}`, rodape, m.hashtags]
    .map((parte) => parte?.trim())
    .filter(Boolean)
    .join('\n\n');
}

export function baixarTexto(nome: string, conteudo: string): void {
  const url = URL.createObjectURL(new Blob([conteudo], { type: 'text/plain;charset=utf-8' }));
  const a = document.createElement('a');
  a.href = url;
  a.download = nome.replace(/[\\/:*?"<>|]/g, '-');
  a.click();
  URL.revokeObjectURL(url);
}
