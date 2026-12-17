import { CvTone } from '../../shared/ui/cv-ui';

// Enums do backend (serializados como número)

export enum StudioFormato {
  Longo = 1,
  Short = 2,
  LongoEShorts = 3,
}

export enum StudioIdeiaStatus {
  Ideia = 1,
  Aprovada = 2,
  EmProducao = 3,
  Publicada = 4,
  Arquivada = 5,
}

export enum StudioVideoTipo {
  Longo = 1,
  Short = 2,
}

export enum StudioVideoStatus {
  Planejamento = 1,
  Gravado = 2,
  Decupagem = 3,
  Exportado = 4,
  Publicado = 5,
}

export enum StudioProporcao {
  Horizontal16x9 = 1,
  Vertical9x16 = 2,
}

export interface Rotulo<T> {
  valor: T;
  texto: string;
  tom: CvTone;
  icone?: string;
}

export const FORMATOS: Rotulo<StudioFormato>[] = [
  { valor: StudioFormato.Longo, texto: 'Vídeo longo', tom: 'info', icone: 'smart_display' },
  { valor: StudioFormato.Short, texto: 'Short / reel', tom: 'purple', icone: 'stay_current_portrait' },
  { valor: StudioFormato.LongoEShorts, texto: 'Longo e shorts', tom: 'success', icone: 'video_library' },
];

export const STATUS_IDEIA: Rotulo<StudioIdeiaStatus>[] = [
  { valor: StudioIdeiaStatus.Ideia, texto: 'Ideia', tom: 'neutral', icone: 'lightbulb' },
  { valor: StudioIdeiaStatus.Aprovada, texto: 'Aprovada', tom: 'info', icone: 'thumb_up' },
  { valor: StudioIdeiaStatus.EmProducao, texto: 'Em produção', tom: 'warning', icone: 'movie' },
  { valor: StudioIdeiaStatus.Publicada, texto: 'Publicada', tom: 'success', icone: 'check_circle' },
  { valor: StudioIdeiaStatus.Arquivada, texto: 'Arquivada', tom: 'neutral', icone: 'inventory_2' },
];

export const TIPOS_VIDEO: Rotulo<StudioVideoTipo>[] = [
  { valor: StudioVideoTipo.Longo, texto: 'Longo', tom: 'info', icone: 'smart_display' },
  { valor: StudioVideoTipo.Short, texto: 'Short', tom: 'purple', icone: 'stay_current_portrait' },
];

export const STATUS_VIDEO: Rotulo<StudioVideoStatus>[] = [
  { valor: StudioVideoStatus.Planejamento, texto: 'Planejamento', tom: 'neutral' },
  { valor: StudioVideoStatus.Gravado, texto: 'Gravado', tom: 'info' },
  { valor: StudioVideoStatus.Decupagem, texto: 'Decupagem', tom: 'warning' },
  { valor: StudioVideoStatus.Exportado, texto: 'Exportado', tom: 'purple' },
  { valor: StudioVideoStatus.Publicado, texto: 'Publicado', tom: 'success' },
];

export const PROPORCOES: Rotulo<StudioProporcao>[] = [
  { valor: StudioProporcao.Horizontal16x9, texto: 'Horizontal 16:9', tom: 'neutral', icone: 'crop_landscape' },
  { valor: StudioProporcao.Vertical9x16, texto: 'Vertical 9:16', tom: 'neutral', icone: 'crop_portrait' },
];

/** Busca o rótulo de um valor; nunca devolve undefined. */
export function rotulo<T>(lista: Rotulo<T>[], valor: T): Rotulo<T> {
  return lista.find((r) => r.valor === valor) ?? { valor, texto: String(valor), tom: 'neutral' };
}

// Ideias ----------------------------------------------------------------------

export interface StudioIdeiaRequest {
  titulo: string;
  descricao: string | null;
  local: string | null;
  formato: StudioFormato;
  status: StudioIdeiaStatus;
  prioridade: number;
  tags: string | null;
  notas: string | null;
}

export interface StudioIdeia extends StudioIdeiaRequest {
  id: string;
  totalLongos: number;
  totalShorts: number;
  dtCriacao: string;
  dtAtualizacao: string | null;
  /** Só no detalhe. */
  videos?: StudioVideoResumo[] | null;
}

// Vídeos ----------------------------------------------------------------------

export interface StudioVideoCriar {
  tipo: StudioVideoTipo;
  titulo: string;
  videoOrigemId: string | null;
  proporcao: StudioProporcao | null;
}

export interface StudioVideoResumo {
  id: string;
  tipo: StudioVideoTipo;
  titulo: string;
  status: StudioVideoStatus;
  proporcao: StudioProporcao;
  dataGravacao: string | null;
  videoOrigemId: string | null;
  videoOrigemTitulo: string | null;
  temRoteiro: boolean;
  dtCriacao: string;
}

export interface StudioRoteiro {
  roteiroHook: string | null;
  roteiroDesenvolvimento: string | null;
  roteiroCta: string | null;
  roteiroFinalizacao: string | null;
  roteiroNotas: string | null;
}

export interface StudioVideoAtualizar extends StudioRoteiro {
  titulo: string;
  status: StudioVideoStatus;
  dataGravacao: string | null;
  proporcao: StudioProporcao;
  normalizarVolume: boolean;
  videoOrigemId: string | null;
  roteiroGeradoPorIa?: boolean;
  roteiroInstrucoes?: string | null;
}

export interface StudioVideo extends StudioVideoResumo, StudioRoteiro {
  ideiaId: string;
  ideiaTitulo: string;
  normalizarVolume: boolean;
  roteiroGeradoPorIa: boolean;
  roteiroInstrucoes: string | null;
  longosDaIdeia: StudioVideoResumo[];
}

/** Tags "a, b" em lista. */
export function listaTags(tags: string | null | undefined): string[] {
  return (tags ?? '')
    .split(',')
    .map((t) => t.trim())
    .filter(Boolean);
}

/** O backend grava em UTC sem o "Z"; sem ele o DatePipe mostraria a hora errada. */
export function utc(data: string | null | undefined): string | null {
  if (!data) return null;
  return /[zZ]|[+-]\d{2}:\d{2}$/.test(data) ? data : `${data}Z`;
}

// ═════════════════════════════════════════════════════════════════════════════
// Roteiro com IA
// ═════════════════════════════════════════════════════════════════════════════

export type BlocoRoteiroIa = 'hook' | 'desenvolvimento' | 'cta' | 'finalizacao' | 'cenas';

export interface StudioRoteiroGerar extends Partial<StudioRoteiro> {
  instrucoes: string | null;
  blocos: BlocoRoteiroIa[];
}

export interface StudioRoteiroProposta {
  hooks: string[];
  desenvolvimento: string | null;
  ctas: { texto: string; momento: string }[];
  finalizacoes: string[];
  cenas: { bloco: string; cena: string }[];
}

export interface StudioRoteiroRevisao {
  comentarios: string[];
  hook: string | null;
  desenvolvimento: string | null;
  cta: string | null;
  finalizacao: string | null;
}

// ═════════════════════════════════════════════════════════════════════════════
// Configuração e agente
// ═════════════════════════════════════════════════════════════════════════════

export interface StudioAgenteStatus {
  conectado: boolean;
  ultimoSinal: string | null;
  nomeMaquina: string | null;
  versao: string | null;
}

export interface StudioConfiguracao {
  instrucoesCanal: string | null;
  limiarSilencio: number;
  respiro: number;
  instrucoesPadrao: string;
  agenteTemToken: boolean;
  agenteTokenGeradoEm: string | null;
  agente: StudioAgenteStatus;
}

// ═════════════════════════════════════════════════════════════════════════════
// Gravações, clipes e tarefas
// ═════════════════════════════════════════════════════════════════════════════

export enum StudioGravacaoStatus {
  Pendente = 1,
  Importando = 2,
  Transcrevendo = 3,
  Pronta = 4,
  Erro = 5,
}

export enum StudioClipeClassificacao {
  Fala = 1,
  SemFala = 2,
  Descartado = 3,
}

export enum StudioPapel {
  Hook = 1,
  Corpo = 2,
  Transicao = 3,
  Finalizacao = 4,
}

export enum StudioTarefaTipo {
  Importar = 1,
  Transcrever = 2,
  Exportar = 3,
  Limpar = 4,
}

export enum StudioTarefaStatus {
  Pendente = 1,
  EmExecucao = 2,
  Concluida = 3,
  Erro = 4,
  Cancelada = 5,
}

export const STATUS_GRAVACAO: Rotulo<StudioGravacaoStatus>[] = [
  { valor: StudioGravacaoStatus.Pendente, texto: 'Na fila', tom: 'neutral', icone: 'schedule' },
  { valor: StudioGravacaoStatus.Importando, texto: 'Importando', tom: 'info', icone: 'sync' },
  { valor: StudioGravacaoStatus.Transcrevendo, texto: 'Transcrevendo', tom: 'purple', icone: 'record_voice_over' },
  { valor: StudioGravacaoStatus.Pronta, texto: 'Pronta', tom: 'success', icone: 'check_circle' },
  { valor: StudioGravacaoStatus.Erro, texto: 'Erro', tom: 'danger', icone: 'error' },
];

export const CLASSIFICACOES: Rotulo<StudioClipeClassificacao>[] = [
  { valor: StudioClipeClassificacao.Fala, texto: 'Com fala', tom: 'info', icone: 'record_voice_over' },
  { valor: StudioClipeClassificacao.SemFala, texto: 'Sem fala', tom: 'purple', icone: 'landscape' },
  { valor: StudioClipeClassificacao.Descartado, texto: 'Descartado', tom: 'neutral', icone: 'block' },
];

export const PAPEIS: Rotulo<StudioPapel>[] = [
  { valor: StudioPapel.Hook, texto: 'Hook', tom: 'warning', icone: 'bolt' },
  { valor: StudioPapel.Corpo, texto: 'Corpo', tom: 'info', icone: 'notes' },
  { valor: StudioPapel.Transicao, texto: 'Transição', tom: 'purple', icone: 'music_note' },
  { valor: StudioPapel.Finalizacao, texto: 'Finalização', tom: 'success', icone: 'flag' },
];

export const STATUS_TAREFA: Rotulo<StudioTarefaStatus>[] = [
  { valor: StudioTarefaStatus.Pendente, texto: 'Na fila', tom: 'neutral' },
  { valor: StudioTarefaStatus.EmExecucao, texto: 'Em execução', tom: 'info' },
  { valor: StudioTarefaStatus.Concluida, texto: 'Concluída', tom: 'success' },
  { valor: StudioTarefaStatus.Erro, texto: 'Erro', tom: 'danger' },
  { valor: StudioTarefaStatus.Cancelada, texto: 'Cancelada', tom: 'neutral' },
];

export interface StudioTarefa {
  id: string;
  tipo: StudioTarefaTipo;
  referenciaId: string;
  status: StudioTarefaStatus;
  progresso: number;
  mensagem: string | null;
  resultadoJson: string | null;
  dtCriacao: string;
  dtInicio: string | null;
  dtFim: string | null;
}

export function tarefaAtiva(t: StudioTarefa | null | undefined): boolean {
  return !!t && (t.status === StudioTarefaStatus.Pendente || t.status === StudioTarefaStatus.EmExecucao);
}

export interface StudioGravacao {
  id: string;
  ideiaId: string;
  caminhoPasta: string;
  status: StudioGravacaoStatus;
  mensagem: string | null;
  totalClipes: number;
  duracaoTotalSeg: number;
  dtCriacao: string;
  tarefaAtiva: StudioTarefa | null;
}

export interface StudioClipe {
  id: string;
  gravacaoId: string;
  nomeArquivo: string;
  ordem: number;
  duracaoSeg: number;
  largura: number;
  altura: number;
  fps: number;
  dtGravacao: string | null;
  classificacao: StudioClipeClassificacao;
  /** 0 a 100 */
  proporcaoFala: number;
  nota: number | null;
  observacao: string | null;
  transcrito: boolean;
  previa?: string | null;
}

/** Palavra transcrita: t = texto, i/f = início e fim (s), p = confiança. */
export interface Palavra {
  t: string;
  i: number;
  f: number;
  p: number;
}

export interface StudioTrecho {
  id: string;
  ordem: number;
  inicio: number;
  fim: number;
  texto: string;
  grupoRepeticao: number | null;
  melhorDoGrupo: boolean;
}

export interface StudioClipeDetalhe extends StudioClipe {
  palavras: Palavra[];
  trechos: StudioTrecho[];
}

/** [inicio, fim] em segundos, dentro do clipe. */
export type Intervalo = [number, number];

export interface StudioSequenciaItem {
  id?: string | null;
  clipeId: string;
  ordem: number;
  inicio: number;
  fim: number;
  cortes: Intervalo[];
  papel: StudioPapel;
  enquadramentoX: number | null;
  rotulo: string | null;
  clipeNome?: string | null;
  clipeLargura?: number;
  clipeAltura?: number;
}

export interface StudioShortSugestao {
  clipeId: string;
  clipeNome: string;
  inicio: number;
  fim: number;
  titulo: string;
  gancho: string;
  motivo: string;
  texto: string;
}

// ═════════════════════════════════════════════════════════════════════════════
// Regras de corte (iguais às do backend em StudioDecupagem.cs)
// ═════════════════════════════════════════════════════════════════════════════

export function mesclar(intervalos: Intervalo[]): Intervalo[] {
  const ordenados = intervalos.filter(([a, b]) => b > a).sort((x, y) => x[0] - y[0]);
  const r: Intervalo[] = [];
  for (const [a, b] of ordenados) {
    const ult = r[r.length - 1];
    if (ult && a <= ult[1]) ult[1] = Math.max(ult[1], b);
    else r.push([a, b]);
  }
  return r;
}

/** Tira de `cortes` o intervalo [a, b] (restaurar trecho cortado). */
export function subtrair(cortes: Intervalo[], a: number, b: number): Intervalo[] {
  const r: Intervalo[] = [];
  for (const [x, y] of cortes) {
    if (y <= a || x >= b) r.push([x, y]);
    else {
      if (x < a) r.push([x, a]);
      if (y > b) r.push([b, y]);
    }
  }
  return r.filter(([x, y]) => y - x > 0.02);
}

export function cortesDeSilencio(palavras: Palavra[], ini: number, fim: number, limiar: number, respiro: number): Intervalo[] {
  const dentro = palavras.filter((p) => p.f > ini && p.i < fim).sort((a, b) => a.i - b.i);
  if (dentro.length === 0) return [];
  const cortes: Intervalo[] = [];
  if (dentro[0].i - ini > limiar) cortes.push([ini, dentro[0].i - respiro]);
  for (let k = 0; k < dentro.length - 1; k++) {
    const a = dentro[k].f;
    const b = dentro[k + 1].i;
    if (b - a > limiar) cortes.push([a + respiro, b - respiro]);
  }
  const ultima = dentro[dentro.length - 1].f;
  if (fim - ultima > limiar) cortes.push([ultima + respiro, fim]);
  return mesclar(cortes.filter(([a, b]) => b - a > 0.05));
}

/** Silêncios + tentativas descartadas de falas repetidas. */
export function cortesAutomaticos(clipe: StudioClipeDetalhe, ini: number, fim: number, limiar: number, respiro: number): Intervalo[] {
  const cortes = cortesDeSilencio(clipe.palavras, ini, fim, limiar, respiro);
  for (const t of clipe.trechos) {
    if (t.grupoRepeticao !== null && !t.melhorDoGrupo && t.fim > ini && t.inicio < fim)
      cortes.push([Math.max(ini, t.inicio - respiro), Math.min(fim, t.fim + respiro)]);
  }
  return mesclar(cortes).map(([a, b]) => [arred(a), arred(b)] as Intervalo);
}

export function trechosMantidos(ini: number, fim: number, cortes: Intervalo[]): Intervalo[] {
  const r: Intervalo[] = [];
  let cursor = ini;
  for (const [a, b] of mesclar(cortes.map(([x, y]) => [Math.max(ini, x), Math.min(fim, y)] as Intervalo))) {
    if (a > cursor) r.push([cursor, a]);
    cursor = Math.max(cursor, b);
  }
  if (fim > cursor) r.push([cursor, fim]);
  return r.filter(([a, b]) => b - a >= 0.05);
}

export function duracaoMantida(item: Pick<StudioSequenciaItem, 'inicio' | 'fim' | 'cortes'>): number {
  return trechosMantidos(item.inicio, item.fim, item.cortes).reduce((s, [a, b]) => s + (b - a), 0);
}

export function arred(n: number): number {
  return Math.round(n * 1000) / 1000;
}

/** 75 → "1:15"; 3725 → "1:02:05". */
export function formatarDuracao(segundos: number): string {
  const s = Math.max(0, Math.round(segundos));
  const h = Math.floor(s / 3600);
  const m = Math.floor((s % 3600) / 60);
  const r = String(s % 60).padStart(2, '0');
  return h > 0 ? `${h}:${String(m).padStart(2, '0')}:${r}` : `${m}:${r}`;
}
