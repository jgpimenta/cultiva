import { ChangeDetectionStrategy, Component, ElementRef, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { YoutubeCanalPublicoService } from '../../core/services/youtube-canal-publico.service';
import {
  YoutubeCanalPublico,
  YoutubeCanalPublicoColeta,
  YoutubeColetaTipo,
  YoutubeMetricasPublicacao,
  YoutubeTipoVideo,
  YoutubeVideoIntervalo,
} from '../../core/models/youtube-canal-publico.model';
import { CV_UI, CvOpcao } from '../../shared/ui/cv-ui';
import { exportarPdf } from '../../shared/exportar-pdf';
import { dataUtc, fmtNumero } from '../youtube/youtube-utils';

type Tom = 'danger' | 'warning' | 'info' | 'success';

const decimal = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 1 });

/** Mesma regra da API: fora do padrão = mais de 3x a mediana e pelo menos 14 dias acima dela. */
const FATOR_FORA_PADRAO = 3;
const FOLGA_MINIMA_DIAS = 14;

/**
 * Canais do YouTube de terceiros: cadastra pelo nome/@handle/link, coleta os dados públicos
 * quando o usuário pede e mostra o histórico, com vídeos longos e Shorts separados.
 */
@Component({
  selector: 'app-youtube-canais',
  standalone: true,
  imports: [DatePipe, MatButtonModule, MatIconModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './youtube-canais.component.html',
  styleUrl: './youtube-canais.component.scss',
})
export class YoutubeCanaisComponent implements OnInit {
  private readonly api = inject(YoutubeCanalPublicoService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly canais = signal<YoutubeCanalPublico[]>([]);
  readonly carregando = signal(true);
  readonly entrada = signal('');
  readonly adicionando = signal(false);
  readonly mensagem = signal<{ texto: string; tom: Tom } | null>(null);

  /** Canal com coleta em andamento. */
  readonly coletandoId = signal<string | null>(null);
  /** Canal com a exportação para PDF em andamento. */
  readonly exportandoId = signal<string | null>(null);
  /** Canal com o histórico aberto e as coletas dele. */
  readonly historicoId = signal<string | null>(null);
  readonly historico = signal<YoutubeCanalPublicoColeta[]>([]);
  readonly carregandoHistorico = signal(false);

  /** Tipo escolhido em cada canal (padrão: longos, ou Shorts se o canal só tem Shorts). */
  private readonly tipos = signal<Record<string, YoutubeTipoVideo>>({});
  /** Listas "5 vídeos mais vistos" abertas (chave: id do canal ou da coleta). */
  readonly topAbertos = signal<ReadonlySet<string>>(new Set());

  readonly fmtNumero = fmtNumero;
  readonly dataUtc = dataUtc;

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.api.listar().subscribe({
      next: (lista) => {
        this.canais.set(lista);
        this.carregando.set(false);
      },
      error: (e) => {
        this.carregando.set(false);
        this.erro(e, 'Não foi possível carregar os canais.');
      },
    });
  }

  adicionar(): void {
    const texto = this.entrada().trim();
    if (!texto || this.adicionando()) return;

    this.adicionando.set(true);
    this.mensagem.set(null);
    this.api.cadastrar(texto).subscribe({
      next: (canal) => {
        this.adicionando.set(false);
        this.entrada.set('');
        this.canais.update((l) => [...l, canal].sort((a, b) => a.titulo.localeCompare(b.titulo, 'pt-BR')));
        this.mensagem.set({ texto: `Canal "${canal.titulo}" adicionado e primeira coleta gravada.`, tom: 'success' });
      },
      error: (e) => {
        this.adicionando.set(false);
        this.erro(e, 'Não foi possível adicionar o canal.');
      },
    });
  }

  coletar(canal: YoutubeCanalPublico): void {
    if (this.coletandoId()) return;

    this.coletandoId.set(canal.id);
    this.mensagem.set(null);
    this.api.coletar(canal.id).subscribe({
      next: (coleta) => {
        this.coletandoId.set(null);
        this.canais.update((l) =>
          l.map((c) => (c.id === canal.id ? { ...c, ultimaColeta: coleta, totalColetas: c.totalColetas + 1 } : c)),
        );
        if (this.historicoId() === canal.id) {
          this.historico.update((h) => [coleta, ...h]);
        }
        this.mensagem.set({ texto: `Coleta de "${canal.titulo}" gravada no histórico.`, tom: 'success' });
      },
      error: (e) => {
        this.coletandoId.set(null);
        this.erro(e, 'Não foi possível coletar os dados do canal.');
      },
    });
  }

  alternarHistorico(canal: YoutubeCanalPublico): void {
    if (this.historicoId() === canal.id) {
      this.historicoId.set(null);
      return;
    }

    this.historicoId.set(canal.id);
    this.historico.set([]);
    this.carregandoHistorico.set(true);
    this.api.historico(canal.id).subscribe({
      next: (lista) => {
        this.historico.set(lista);
        this.carregandoHistorico.set(false);
      },
      error: (e) => {
        this.carregandoHistorico.set(false);
        this.erro(e, 'Não foi possível carregar o histórico.');
      },
    });
  }

  /** Exporta para PDF o card do canal como está na tela (tipo escolhido e listas abertas). */
  async exportar(canal: YoutubeCanalPublico, cartao: HTMLElement): Promise<void> {
    if (this.exportandoId()) return;

    this.exportandoId.set(canal.id);
    try {
      const hoje = new Date().toLocaleDateString('pt-BR').replaceAll('/', '-');
      await exportarPdf(cartao, this.host.nativeElement, `${canal.titulo} - ${hoje}`);
    } finally {
      this.exportandoId.set(null);
    }
  }

  remover(canal: YoutubeCanalPublico): void {
    if (!confirm(`Remover "${canal.titulo}" da lista? O histórico de coletas fica guardado.`)) return;

    this.api.remover(canal.id).subscribe({
      next: () => {
        this.canais.update((l) => l.filter((c) => c.id !== canal.id));
        if (this.historicoId() === canal.id) this.historicoId.set(null);
      },
      error: (e) => this.erro(e, 'Não foi possível remover o canal.'),
    });
  }

  // ─── Longos x Shorts ──────────────────────────────────────────────────────

  tipo(canal: YoutubeCanalPublico): YoutubeTipoVideo {
    const escolhido = this.tipos()[canal.id];
    if (escolhido) return escolhido;
    const u = canal.ultimaColeta;
    return u && !u.longos.total && u.shorts.total ? 'shorts' : 'longos';
  }

  escolherTipo(canal: YoutubeCanalPublico, tipo: string): void {
    this.tipos.update((t) => ({ ...t, [canal.id]: tipo as YoutubeTipoVideo }));
  }

  opcoesTipo(coleta: YoutubeCanalPublicoColeta | null | undefined): CvOpcao[] {
    const qtd = (v?: number | null) => (v == null ? '' : ` (${fmtNumero(v)})`);
    return [
      { valor: 'longos', texto: `Vídeos longos${qtd(coleta?.longos.total)}` },
      { valor: 'shorts', texto: `Shorts${qtd(coleta?.shorts.total)}` },
    ];
  }

  dadosTipo(coleta: YoutubeCanalPublicoColeta, tipo: YoutubeTipoVideo): YoutubeColetaTipo {
    return tipo === 'shorts' ? coleta.shorts : coleta.longos;
  }

  nomeTipo(tipo: YoutubeTipoVideo): string {
    return tipo === 'shorts' ? 'Shorts' : 'vídeos longos';
  }

  // ─── "5 vídeos mais vistos" (exibir/ocultar) ─────────────────────────────

  topAberto(chave: string): boolean {
    return this.topAbertos().has(chave);
  }

  alternarTop(chave: string): void {
    this.topAbertos.update((s) => {
      const novo = new Set(s);
      if (novo.has(chave)) novo.delete(chave);
      else novo.add(chave);
      return novo;
    });
  }

  // ─── Apoio à exibição ─────────────────────────────────────────────────────

  foraDoPadrao(m: YoutubeMetricasPublicacao, v: YoutubeVideoIntervalo): boolean {
    const med = m.medianaIntervaloDias;
    const d = v.diasDesdeAnterior;
    return med != null && d != null && d > med * FATOR_FORA_PADRAO && d > med + FOLGA_MINIMA_DIAS;
  }

  linkVideo(tipo: YoutubeTipoVideo, videoId: string): string {
    return tipo === 'shorts' ? `https://www.youtube.com/shorts/${videoId}` : `https://www.youtube.com/watch?v=${videoId}`;
  }

  /** Diferença de inscritos para a coleta anterior do histórico (lista vem da mais nova para a mais antiga). */
  variacaoInscritos(indice: number): number | null {
    const lista = this.historico();
    const atual = lista[indice]?.inscritos;
    const anterior = lista.slice(indice + 1).find((c) => c.inscritos != null)?.inscritos;
    return atual == null || anterior == null ? null : atual - anterior;
  }

  /** "2026-11" -> "nov. 2026" */
  fmtMes(mes: string): string {
    const [a, m] = mes.split('-').map(Number);
    return new Date(a, m - 1, 1).toLocaleDateString('pt-BR', { month: 'short', year: 'numeric' }).replace(' de ', ' ');
  }

  fmtDias(v?: number | null): string {
    if (v == null) return '—';
    return `${decimal.format(v)} ${v === 1 ? 'dia' : 'dias'}`;
  }

  fmtDecimal(v?: number | null): string {
    return v == null ? '—' : decimal.format(v);
  }

  fmtVariacao(v: number | null): string {
    if (v === null) return '';
    return v > 0 ? `+${fmtNumero(v)}` : fmtNumero(v);
  }

  private erro(e: unknown, padrao: string): void {
    const texto = e instanceof HttpErrorResponse && e.error?.message ? e.error.message : padrao;
    this.mensagem.set({ texto, tom: 'danger' });
  }
}
