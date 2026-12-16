/** Situação do canal do YouTube de um projeto (YoutubeContaDTO da API). */
export interface YoutubeConta {
  projetoId: string;
  projetoTitulo: string;
  integracaoConfigurada: boolean;
  conectada: boolean;
  canalId?: string | null;
  canalTitulo?: string | null;
  canalHandle?: string | null;
  canalThumbnail?: string | null;
  inscritos?: number | null;
  dtInscritos?: string | null;
  dtUltimaSincronizacao?: string | null;
  avisosUltimaSincronizacao: string[];
  /** Período coberto pelos relatórios diários de impressões e CTR (yyyy-MM-dd). */
  impressoesDesde?: string | null;
  impressoesAte?: string | null;
  totalLongos: number;
  totalShorts: number;
  podeGerenciarConta: boolean;
  podeAtualizar: boolean;
}

export interface YoutubeParticipacao {
  nome: string;
  percentual: number;
}

/** Vídeo com os indicadores de uma coleta. Percentuais de 0 a 100; null = a API não devolveu. */
export interface YoutubeVideo {
  id: string;
  videoId: string;
  titulo: string;
  link: string;
  thumbnail?: string | null;
  dtPostagem: string;
  duracaoSegundos: number;
  ehShort: boolean;
  dtColeta?: string | null;
  visualizacoes?: number | null;
  horasExibicao?: number | null;
  inscritosGanhos?: number | null;
  impressoes?: number | null;
  taxaCliques?: number | null;
  duracaoMediaSegundos?: number | null;
  porcentagemMediaVisualizada?: number | null;
  retencaoTotal?: number | null;
  retencao30s?: number | null;
  origensTrafego: YoutubeParticipacao[];
  dispositivos: YoutubeParticipacao[];
  visualizacoesEngajadas?: number | null;
  percentualContinuaram?: number | null;
  percentualIgnoraram?: number | null;
}

export interface YoutubeSincronizacaoResultado {
  dtColeta: string;
  videosNovos: number;
  videosAtualizados: number;
  /** Vídeos não públicos (não listados, privados, agendados) que ficaram de fora. */
  videosNaoPublicosIgnorados: number;
  /** Vídeos que estavam na lista e saíram por não serem públicos. */
  videosOcultados: number;
  inscritos?: number | null;
  avisos: string[];
}
