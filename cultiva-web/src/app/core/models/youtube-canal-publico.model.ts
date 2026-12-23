/** Canal do YouTube de terceiros acompanhado com dados públicos. */
export interface YoutubeCanalPublico {
  id: string;
  canalId: string;
  titulo: string;
  handle?: string | null;
  thumbnail?: string | null;
  link: string;
  dtCriacaoCanal?: string | null;
  totalColetas: number;
  ultimaColeta?: YoutubeCanalPublicoColeta | null;
}

export type YoutubeTipoVideo = 'longos' | 'shorts';

/** Foto dos dados públicos do canal no dia da coleta. */
export interface YoutubeCanalPublicoColeta {
  id: string;
  dtColeta: string;
  /** Nulo quando o canal oculta o número de inscritos (ou não foi anotado). */
  inscritos?: number | null;
  /** Estatística do canal (videoCount). */
  videosPublicados?: number | null;
  /** Vídeos públicos contados na playlist de envios. */
  totalVideos?: number | null;
  /** Registrada à mão (dados anotados; campos podem faltar). */
  manual: boolean;
  observacao?: string | null;
  longos: YoutubeColetaTipo;
  shorts: YoutubeColetaTipo;
}

/** Dados de um tipo de vídeo (longos ou Shorts) numa coleta. */
export interface YoutubeColetaTipo {
  /** Vídeos do tipo até a data da coleta. Nulo = não calculado. */
  total?: number | null;
  /** Nulo = coleta sem a lista de vídeos. */
  metricas?: YoutubeMetricasPublicacao | null;
  /** Os 5 mais vistos do tipo (na coleta manual: vídeos anotados). */
  topVideos: YoutubeCanalPublicoTopVideo[];
}

export interface YoutubeMetricasPublicacao {
  dtPrimeiroVideo?: string | null;
  dtUltimoVideo?: string | null;
  mediaVideosMes?: number | null;
  /** Intervalo típico (mediana) entre duas postagens seguidas, em dias. */
  medianaIntervaloDias?: number | null;
  mediaIntervaloUltimos10Dias?: number | null;
  /** Do mais novo para o mais antigo. */
  ultimosVideos: YoutubeVideoIntervalo[];
  /** Nulo em coleta manual (visualizações da época desconhecidas). */
  visualizacoesMensais?: YoutubeVisualizacoesMes[] | null;
  intervalosForaPadrao: YoutubeIntervaloForaPadrao[];
}

export interface YoutubeCanalPublicoTopVideo {
  posicao: number;
  /** Nulo quando o vídeo anotado à mão não foi localizado no YouTube. */
  videoId?: string | null;
  titulo: string;
  thumbnail?: string | null;
  link?: string | null;
  dtPublicacao?: string | null;
  visualizacoes: number;
}

export interface YoutubeVideoIntervalo {
  videoId: string;
  titulo: string;
  dtPublicacao: string;
  visualizacoes: number;
  diasDesdeAnterior?: number | null;
}

export interface YoutubeVisualizacoesMes {
  /** yyyy-MM */
  mes: string;
  parcial: boolean;
  videos: number;
  visualizacoes: number;
  mediaVisualizacoes?: number | null;
}

export interface YoutubeIntervaloForaPadrao {
  dtAnterior: string;
  tituloAnterior: string;
  dtSeguinte: string;
  tituloSeguinte: string;
  dias: number;
}
