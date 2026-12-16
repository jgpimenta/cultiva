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
