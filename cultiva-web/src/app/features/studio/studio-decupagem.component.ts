import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  HostListener,
  OnDestroy,
  OnInit,
  computed,
  inject,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { StudioAgenteService } from '../../core/services/studio-agente.service';
import {
  CLASSIFICACOES,
  Intervalo,
  PAPEIS,
  Palavra,
  StudioClipe,
  StudioClipeClassificacao,
  StudioClipeDetalhe,
  StudioPapel,
  StudioTrecho,
  cortesAutomaticos,
  formatarDuracao,
  rotulo,
} from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI, CvOpcao } from '../../shared/ui/cv-ui';
import { StudioEdicaoStore } from './studio-edicao.store';

type Filtro = 'todos' | 'fala' | 'semfala' | 'descartados';

interface PalavraVista {
  k: number;
  p: Palavra;
  /** Pausa antes desta palavra (s), quando passa do limite. */
  pausa: number;
}

interface Paragrafo {
  trecho: StudioTrecho | null;
  palavras: PalavraVista[];
}

@Component({
  selector: 'app-studio-decupagem',
  standalone: true,
  imports: [FormsModule, RouterLink, MatButtonModule, MatIconModule, MatSelectModule, MatSlideToggleModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-decupagem.component.html',
  styleUrl: './studio-decupagem.component.scss',
})
export class StudioDecupagemComponent implements OnInit, OnDestroy {
  readonly edicao = inject(StudioEdicaoStore);
  readonly agente = inject(StudioAgenteService);

  readonly irParaSequencia = output<void>();

  private readonly player = viewChild<ElementRef<HTMLVideoElement>>('player');

  readonly formatarDuracao = formatarDuracao;
  readonly papeis = PAPEIS;
  readonly classificacoes = CLASSIFICACOES;
  readonly Classe = StudioClipeClassificacao;

  readonly filtro = signal<Filtro>('todos');
  readonly selecionadoId = signal<string | null>(null);
  readonly detalhe = signal<StudioClipeDetalhe | null>(null);
  readonly carregandoDetalhe = signal(false);
  readonly erro = signal<string | null>(null);
  readonly tempo = signal(0);
  readonly tocando = signal(false);
  readonly selecao = signal<Intervalo | null>(null);
  readonly previaSemCortes = signal(false);
  readonly autoLimpar = signal(true);
  readonly adicionado = signal<string | null>(null);
  readonly erroPlayer = signal(false);
  papel: StudioPapel = StudioPapel.Corpo;

  private ancora: number | null = null;
  private pararEm: number | null = null;

  readonly opcoesFiltro = computed<CvOpcao[]>(() => {
    const l = this.edicao.clipes();
    const n = (c: StudioClipeClassificacao) => l.filter((x) => x.classificacao === c).length;
    return [
      { valor: 'todos', texto: `Todos (${l.length})` },
      { valor: 'fala', texto: `Com fala (${n(StudioClipeClassificacao.Fala)})` },
      { valor: 'semfala', texto: `Sem fala (${n(StudioClipeClassificacao.SemFala)})` },
      { valor: 'descartados', texto: `Descartados (${n(StudioClipeClassificacao.Descartado)})` },
    ];
  });

  readonly lista = computed(() => {
    const f = this.filtro();
    const l = this.edicao.clipes();
    switch (f) {
      case 'fala':
        return l.filter((c) => c.classificacao === StudioClipeClassificacao.Fala);
      case 'semfala':
        return l.filter((c) => c.classificacao === StudioClipeClassificacao.SemFala);
      case 'descartados':
        return l.filter((c) => c.classificacao === StudioClipeClassificacao.Descartado);
      default:
        return l.filter((c) => c.classificacao !== StudioClipeClassificacao.Descartado);
    }
  });

  readonly clipe = computed(() => {
    const id = this.selecionadoId();
    return id ? this.edicao.clipesPorId().get(id) ?? null : null;
  });

  /** Palavras agrupadas pelas frases detectadas, com as pausas longas marcadas. */
  readonly paragrafos = computed<Paragrafo[]>(() => {
    const d = this.detalhe();
    if (!d) return [];
    const limiar = this.edicao.limiar();
    const vistas: PalavraVista[] = d.palavras.map((p, k) => ({
      k,
      p,
      pausa: k === 0 ? (p.i > limiar ? p.i : 0) : p.i - d.palavras[k - 1].f > limiar ? p.i - d.palavras[k - 1].f : 0,
    }));
    if (d.trechos.length === 0) return [{ trecho: null, palavras: vistas }];

    const r: Paragrafo[] = d.trechos.map((t) => ({ trecho: t, palavras: [] }));
    let t = 0;
    for (const v of vistas) {
      while (t < d.trechos.length - 1 && v.p.i >= d.trechos[t + 1].inicio - 0.01) t++;
      r[t].palavras.push(v);
    }
    return r.filter((x) => x.palavras.length > 0);
  });

  /** Cortes que a prévia pula (silêncio + tentativas repetidas). */
  readonly cortesPrevia = computed<Intervalo[]>(() => {
    const d = this.detalhe();
    if (!d || !d.palavras.length) return [];
    return cortesAutomaticos(d, 0, d.duracaoSeg, this.edicao.limiar(), this.edicao.respiro());
  });

  readonly palavraAtual = computed(() => {
    const d = this.detalhe();
    const t = this.tempo();
    if (!d) return -1;
    return d.palavras.findIndex((p) => t >= p.i && t < p.f + 0.05);
  });

  readonly temRepeticao = computed(() => !!this.detalhe()?.trechos.some((t) => t.grupoRepeticao !== null));

  ngOnInit(): void {
    this.agente.acompanhar();
    const primeiro = this.lista()[0];
    if (primeiro) this.selecionar(primeiro);
  }

  ngOnDestroy(): void {
    this.agente.parar();
  }

  mudarFiltro(f: string): void {
    this.filtro.set(f as Filtro);
  }

  selecionar(c: StudioClipe): void {
    if (this.selecionadoId() === c.id) return;
    this.selecionadoId.set(c.id);
    this.selecao.set(null);
    this.ancora = null;
    this.pararEm = null;
    this.tempo.set(0);
    this.erroPlayer.set(false);
    this.adicionado.set(null);
    this.detalhe.set(this.edicao.detalheEmCache(c.id) ?? null);
    this.carregandoDetalhe.set(!this.detalhe());
    this.edicao.obterDetalhe(c.id).subscribe({
      next: (d) => {
        if (this.selecionadoId() !== c.id) return;
        this.detalhe.set(d);
        this.carregandoDetalhe.set(false);
      },
      error: (err) => {
        this.carregandoDetalhe.set(false);
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar o clipe.'));
      },
    });
  }

  /** Clique numa palavra: vai até ela. Shift+clique: seleciona da última palavra clicada até esta. */
  clicarPalavra(k: number, evento: MouseEvent): void {
    const d = this.detalhe();
    if (!d) return;
    const p = d.palavras[k];
    if (evento.shiftKey && this.ancora !== null) {
      const a = Math.min(this.ancora, k);
      const b = Math.max(this.ancora, k);
      this.selecao.set([Math.max(0, d.palavras[a].i - 0.1), Math.min(d.duracaoSeg, d.palavras[b].f + 0.15)]);
    } else {
      this.ancora = k;
      this.selecao.set(null);
      this.irPara(p.i);
    }
  }

  /** Seleciona a frase inteira. */
  selecionarTrecho(t: StudioTrecho): void {
    const d = this.detalhe()!;
    this.selecao.set([Math.max(0, t.inicio - 0.1), Math.min(d.duracaoSeg, t.fim + 0.15)]);
    this.irPara(t.inicio);
  }

  naSelecao(p: Palavra): boolean {
    const s = this.selecao();
    return !!s && p.i >= s[0] - 0.01 && p.f <= s[1] + 0.01;
  }

  marcarEntrada(): void {
    const t = this.tempoPlayer();
    const s = this.selecao();
    const fim = s && s[1] > t ? s[1] : this.clipe()!.duracaoSeg;
    this.selecao.set([t, fim]);
  }

  marcarSaida(): void {
    const t = this.tempoPlayer();
    const s = this.selecao();
    const ini = s && s[0] < t ? s[0] : 0;
    this.selecao.set([ini, t]);
  }

  ouvirSelecao(): void {
    const s = this.selecao();
    if (!s) return;
    this.pararEm = s[1];
    this.irPara(s[0], true);
  }

  adicionar(): void {
    const c = this.clipe();
    if (!c) return;
    const s = this.selecao() ?? [0, c.duracaoSeg];
    const temFala = !!this.detalhe()?.palavras.length;
    this.edicao.adicionar(c, s[0], s[1], this.papel, temFala && this.autoLimpar());
    this.adicionado.set(`${rotulo(PAPEIS, this.papel).texto} adicionado à sequência (${formatarDuracao(s[1] - s[0])}).`);
    this.selecao.set(null);
  }

  classificar(c: StudioClipeClassificacao): void {
    const clipe = this.clipe();
    if (!clipe || clipe.classificacao === c) return;
    this.salvarClipe(clipe, c, clipe.nota);
  }

  avaliar(nota: number): void {
    const clipe = this.clipe();
    if (!clipe) return;
    this.salvarClipe(clipe, clipe.classificacao, clipe.nota === nota ? null : nota);
  }

  private salvarClipe(clipe: StudioClipe, classificacao: StudioClipeClassificacao, nota: number | null): void {
    this.edicao.atualizarClipe(clipe.id, classificacao, nota, clipe.observacao).subscribe({
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível salvar o clipe.')),
    });
  }

  // ── Player ──────────────────────────────────────────────────────────────

  aoAtualizarTempo(): void {
    const v = this.player()?.nativeElement;
    if (!v) return;
    const t = v.currentTime;
    this.tempo.set(t);

    if (this.pararEm !== null && t >= this.pararEm) {
      v.pause();
      this.pararEm = null;
      return;
    }
    if (this.previaSemCortes() && !v.paused) {
      const corte = this.cortesPrevia().find(([a, b]) => t >= a && t < b - 0.05);
      if (corte) v.currentTime = corte[1];
    }
  }

  private irPara(t: number, tocar = false): void {
    const v = this.player()?.nativeElement;
    if (!v) return;
    v.currentTime = t;
    this.tempo.set(t);
    if (tocar) void v.play();
  }

  private tempoPlayer(): number {
    return Math.round((this.player()?.nativeElement.currentTime ?? 0) * 1000) / 1000;
  }

  // ── Atalhos: I = entrada, O = saída, A = adicionar, Espaço = tocar/pausar ──

  @HostListener('document:keydown', ['$event'])
  atalho(e: KeyboardEvent): void {
    const alvo = e.target as HTMLElement;
    if (['INPUT', 'TEXTAREA', 'SELECT'].includes(alvo.tagName) || alvo.isContentEditable || !this.clipe()) return;
    if (e.ctrlKey || e.metaKey || e.altKey) return;
    const tecla = e.key.toLowerCase();
    if (tecla === 'i') this.marcarEntrada();
    else if (tecla === 'o') this.marcarSaida();
    else if (tecla === 'a') this.adicionar();
    else if (tecla === ' ' && alvo.tagName !== 'BUTTON' && alvo.tagName !== 'VIDEO') {
      const v = this.player()?.nativeElement;
      if (!v) return;
      e.preventDefault();
      if (v.paused) void v.play();
      else v.pause();
    } else return;
  }

  classe(c: StudioClipe) {
    return rotulo(CLASSIFICACOES, c.classificacao);
  }

  estrelas(n: number | null): number[] {
    return [1, 2, 3, 4, 5].map((k) => (n !== null && k <= n ? 1 : 0));
  }
}
