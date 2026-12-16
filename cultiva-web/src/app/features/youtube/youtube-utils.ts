import { YoutubeParticipacao, YoutubeVideo } from '../../core/models/youtube.model';

/** Uma busca nova só faz sentido depois de 1 hora (mesma regra da API). */
export const INTERVALO_MINIMO_MS = 60 * 60 * 1000;

const inteiro = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 0 });
const decimal = new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 });
const compacto = new Intl.NumberFormat('pt-BR', { notation: 'compact', maximumFractionDigits: 1 });

export const vazio = (v: unknown): v is null | undefined => v === null || v === undefined;

export function fmtNumero(v?: number | null): string {
  return vazio(v) ? '—' : inteiro.format(v);
}

export function fmtCompacto(v?: number | null): string {
  return vazio(v) ? '—' : v < 10000 ? inteiro.format(v) : compacto.format(v);
}

export function fmtDecimal(v?: number | null): string {
  return vazio(v) ? '—' : decimal.format(v);
}

export function fmtPercentual(v?: number | null): string {
  return vazio(v) ? '—' : `${decimal.format(v)}%`;
}

/** Segundos em m:ss ou h:mm:ss. */
export function fmtTempo(segundos?: number | null): string {
  if (vazio(segundos)) return '—';
  const total = Math.round(segundos);
  const h = Math.floor(total / 3600);
  const m = Math.floor((total % 3600) / 60);
  const s = total % 60;
  const ss = String(s).padStart(2, '0');
  return h > 0 ? `${h}:${String(m).padStart(2, '0')}:${ss}` : `${m}:${ss}`;
}

/** "Pesquisa do YouTube 45,0% · Vídeos sugeridos 30,1% · ..." */
export function fmtTop(lista: YoutubeParticipacao[]): string {
  return lista.length === 0 ? '—' : lista.map((p) => `${p.nome} ${fmtPercentual(p.percentual)}`).join(' · ');
}

/** Minutos desde a data (UTC da API) até agora. */
export function minutosDesde(dataIso?: string | null): number | null {
  if (!dataIso) return null;
  const data = new Date(dataIso.endsWith('Z') || dataIso.includes('+') ? dataIso : dataIso + 'Z');
  return Math.floor((Date.now() - data.getTime()) / 60000);
}

/** Data ISO da API (UTC sem "Z") para Date. */
export function dataUtc(dataIso?: string | null): Date | null {
  if (!dataIso) return null;
  return new Date(dataIso.endsWith('Z') || dataIso.includes('+') ? dataIso : dataIso + 'Z');
}

// ─── Destaques (cartões de KPI) ─────────────────────────────────────────────

export interface Destaque {
  rotulo: string;
  icone: string;
  tom: 'melhor' | 'pior';
  video: YoutubeVideo | null;
  valor: string;
  detalhe?: string;
}

export interface Indicador {
  rotuloMelhor: string;
  rotuloPior: string;
  icone: string;
  valor: (v: YoutubeVideo) => number | null | undefined;
  formatar: (n: number) => string;
  detalhe?: (v: YoutubeVideo) => string;
}

/** Para cada indicador, o melhor e o pior vídeo (só entre os que têm o dado). */
export function montarDestaques(videos: YoutubeVideo[], indicadores: Indicador[]): { melhores: Destaque[]; piores: Destaque[] } {
  const melhores: Destaque[] = [];
  const piores: Destaque[] = [];

  for (const ind of indicadores) {
    const comDado = videos.filter((v) => !vazio(ind.valor(v)));
    const ordenados = [...comDado].sort((a, b) => (ind.valor(b) as number) - (ind.valor(a) as number));
    const melhor = ordenados[0] ?? null;
    const pior = ordenados.length > 1 ? ordenados[ordenados.length - 1] : null;

    melhores.push(criar(ind, ind.rotuloMelhor, 'melhor', melhor));
    piores.push(criar(ind, ind.rotuloPior, 'pior', pior));
  }

  return { melhores, piores };
}

function criar(ind: Indicador, rotulo: string, tom: 'melhor' | 'pior', video: YoutubeVideo | null): Destaque {
  return {
    rotulo,
    icone: ind.icone,
    tom,
    video,
    valor: video ? ind.formatar(ind.valor(video) as number) : '—',
    detalhe: video && ind.detalhe ? ind.detalhe(video) : undefined,
  };
}

// ─── Ordenação da tabela ────────────────────────────────────────────────────

export type ChaveOrdem = keyof YoutubeVideo;

export function ordenar(videos: YoutubeVideo[], chave: ChaveOrdem, crescente: boolean): YoutubeVideo[] {
  const fator = crescente ? 1 : -1;
  return [...videos].sort((a, b) => {
    const va = a[chave] as unknown;
    const vb = b[chave] as unknown;
    if (vazio(va) && vazio(vb)) return 0;
    if (vazio(va)) return 1; // sem dado sempre no fim
    if (vazio(vb)) return -1;
    if (typeof va === 'number' && typeof vb === 'number') return (va - vb) * fator;
    return String(va).localeCompare(String(vb), 'pt-BR') * fator;
  });
}
