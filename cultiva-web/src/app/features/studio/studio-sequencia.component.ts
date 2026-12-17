import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnDestroy,
  OnInit,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CdkDragDrop, DragDropModule } from '@angular/cdk/drag-drop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { forkJoin, of } from 'rxjs';
import { StudioAgenteService } from '../../core/services/studio-agente.service';
import {
  Intervalo,
  PAPEIS,
  Palavra,
  StudioPapel,
  StudioSequenciaItem,
  arred,
  cortesAutomaticos,
  duracaoMantida,
  formatarDuracao,
  mesclar,
  rotulo,
  subtrair,
  trechosMantidos,
} from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI } from '../../shared/ui/cv-ui';
import { StudioEdicaoStore } from './studio-edicao.store';

interface SegmentoRegua {
  indice: number;
  largura: number;
  papel: StudioPapel;
  titulo: string;
}

@Component({
  selector: 'app-studio-sequencia',
  standalone: true,
  imports: [FormsModule, DragDropModule, MatButtonModule, MatIconModule, MatSelectModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-sequencia.component.html',
  styleUrl: './studio-sequencia.component.scss',
})
export class StudioSequenciaComponent implements OnInit, OnDestroy {
  readonly edicao = inject(StudioEdicaoStore);
  readonly agente = inject(StudioAgenteService);

  private readonly player = viewChild<ElementRef<HTMLVideoElement>>('player');

  readonly formatarDuracao = formatarDuracao;
  readonly duracaoMantida = duracaoMantida;
  readonly papeis = PAPEIS;
  readonly Papel = StudioPapel;

  readonly erro = signal<string | null>(null);
  readonly salvoAgora = signal(false);
  readonly aberto = signal<number | null>(null);
  readonly limpando = signal(false);

  // Reprodução da sequência
  readonly tocandoIndice = signal<number | null>(null);
  readonly tempoSequencia = signal(0);
  private raf = 0;

  /** Limite do hook: 30 s no longo, 5 s no short. */
  readonly limiteHook = computed(() => (this.edicao.ehShort() ? 5 : 30));

  readonly regua = computed<SegmentoRegua[]>(() => {
    const total = this.edicao.duracaoTotal() || 1;
    return this.edicao.sequencia().map((i, k) => ({
      indice: k,
      largura: (duracaoMantida(i) / total) * 100,
      papel: i.papel,
      titulo: `${k + 1}. ${i.rotulo || i.clipeNome} (${formatarDuracao(duracaoMantida(i))})`,
    }));
  });

  /** Posição do limite do hook na régua (%), ou null se a sequência for mais curta. */
  readonly marcaHook = computed(() => {
    const total = this.edicao.duracaoTotal();
    return total > this.limiteHook() ? (this.limiteHook() / total) * 100 : null;
  });

  /** Itens que aparecem dentro dos primeiros segundos. */
  readonly itensNoHook = computed(() => {
    let acumulado = 0;
    const r: string[] = [];
    for (const i of this.edicao.sequencia()) {
      if (acumulado >= this.limiteHook()) break;
      r.push(i.rotulo || i.clipeNome || 'clipe');
      acumulado += duracaoMantida(i);
    }
    return r;
  });

  readonly inicioDosItens = computed(() => {
    let acc = 0;
    return this.edicao.sequencia().map((i) => {
      const ini = acc;
      acc += duracaoMantida(i);
      return ini;
    });
  });

  ngOnInit(): void {
    this.agente.acompanhar();
  }

  ngOnDestroy(): void {
    this.agente.parar();
    cancelAnimationFrame(this.raf);
  }

  soltar(e: CdkDragDrop<StudioSequenciaItem[]>): void {
    const de = e.previousIndex;
    const para = e.currentIndex;
    this.edicao.mover(de, para);
    // O editor aberto acompanha o seu item
    const a = this.aberto();
    if (a === null) return;
    if (a === de) this.aberto.set(para);
    else if (de < a && para >= a) this.aberto.set(a - 1);
    else if (de > a && para <= a) this.aberto.set(a + 1);
  }

  alternar(k: number): void {
    if (this.aberto() === k) {
      this.aberto.set(null);
      return;
    }
    this.aberto.set(k);
    const item = this.edicao.sequencia()[k];
    this.edicao.obterDetalhe(item.clipeId).subscribe({
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível carregar a transcrição.')),
    });
  }

  palavras(item: StudioSequenciaItem): Palavra[] {
    const d = this.edicao.detalheEmCache(item.clipeId);
    if (!d) return [];
    return d.palavras.filter((p) => p.f > item.inicio && p.i < item.fim);
  }

  cortada(item: StudioSequenciaItem, p: Palavra): boolean {
    const meio = (p.i + p.f) / 2;
    return item.cortes.some(([a, b]) => meio >= a && meio <= b);
  }

  /** Clique na palavra: corta (até o começo da próxima) ou devolve. */
  alternarPalavra(k: number, item: StudioSequenciaItem, lista: Palavra[], j: number): void {
    const p = lista[j];
    const fim = j < lista.length - 1 ? lista[j + 1].i : Math.min(item.fim, p.f + 0.1);
    const ini = j > 0 ? Math.max(lista[j - 1].f, p.i - 0.05) : p.i;
    const cortes = this.cortada(item, p) ? subtrair(item.cortes, ini, fim) : mesclar([...item.cortes, [ini, fim]]);
    this.edicao.atualizarItem(k, { cortes: cortes.map(([a, b]) => [arred(a), arred(b)] as Intervalo) });
  }

  restaurarCorte(k: number, item: StudioSequenciaItem, c: Intervalo): void {
    this.edicao.atualizarItem(k, { cortes: item.cortes.filter((x) => x !== c) });
  }

  autoLimpar(k: number): void {
    const item = this.edicao.sequencia()[k];
    this.edicao.obterDetalhe(item.clipeId).subscribe((d) => {
      const cortes = d.palavras.length ? cortesAutomaticos(d, item.inicio, item.fim, this.edicao.limiar(), this.edicao.respiro()) : [];
      this.edicao.atualizarItem(k, { cortes });
    });
  }

  autoLimparTudo(): void {
    const itens = this.edicao.sequencia();
    if (!itens.length) return;
    this.limpando.set(true);
    const ids = [...new Set(itens.map((i) => i.clipeId))];
    forkJoin(ids.length ? ids.map((id) => this.edicao.obterDetalhe(id)) : [of(null)]).subscribe({
      next: () => {
        itens.forEach((item, k) => {
          const d = this.edicao.detalheEmCache(item.clipeId);
          if (d?.palavras.length)
            this.edicao.atualizarItem(k, {
              cortes: cortesAutomaticos(d, item.inicio, item.fim, this.edicao.limiar(), this.edicao.respiro()),
            });
        });
        this.limpando.set(false);
      },
      error: (err) => {
        this.limpando.set(false);
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar as transcrições.'));
      },
    });
  }

  semCortes(k: number): void {
    this.edicao.atualizarItem(k, { cortes: [] });
  }

  mudarJanela(k: number, item: StudioSequenciaItem, campo: 'inicio' | 'fim', valor: number): void {
    const duracao = this.edicao.clipesPorId().get(item.clipeId)?.duracaoSeg ?? item.fim;
    let ini = campo === 'inicio' ? valor : item.inicio;
    let fim = campo === 'fim' ? valor : item.fim;
    ini = Math.max(0, Math.min(ini, duracao));
    fim = Math.max(ini + 0.1, Math.min(fim, duracao));
    this.edicao.atualizarItem(k, {
      inicio: arred(ini),
      fim: arred(fim),
      cortes: item.cortes.filter(([a, b]) => b > ini && a < fim),
    });
  }

  precisaEnquadrar(item: StudioSequenciaItem): boolean {
    const c = this.edicao.clipesPorId().get(item.clipeId);
    const l = c?.largura ?? item.clipeLargura ?? 0;
    const a = c?.altura ?? item.clipeAltura ?? 0;
    return this.edicao.vertical() && l > a;
  }

  /** Largura da janela 9:16 sobre a imagem 16:9 (%). */
  larguraJanela(item: StudioSequenciaItem): number {
    const c = this.edicao.clipesPorId().get(item.clipeId);
    const l = c?.largura || 16;
    const a = c?.altura || 9;
    return Math.min(100, ((a * 9) / 16 / l) * 100);
  }

  salvar(): void {
    this.erro.set(null);
    this.edicao.salvar().subscribe({
      next: () => this.salvoAgora.set(true),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível salvar a sequência.')),
    });
  }

  remover(k: number): void {
    if (this.tocandoIndice() !== null) this.parar();
    this.edicao.remover(k);
    if (this.aberto() === k) this.aberto.set(null);
  }

  papel(item: StudioSequenciaItem) {
    return rotulo(PAPEIS, item.papel);
  }

  // ── Reprodução da sequência (pula os cortes, troca de clipe sozinho) ──────

  tocar(desde = 0): void {
    if (!this.edicao.sequencia().length) return;
    this.carregarItem(desde);
  }

  parar(): void {
    cancelAnimationFrame(this.raf);
    this.player()?.nativeElement.pause();
    this.tocandoIndice.set(null);
  }

  private carregarItem(k: number): void {
    const itens = this.edicao.sequencia();
    const v = this.player()?.nativeElement;
    if (!v || k >= itens.length) {
      this.parar();
      return;
    }
    const item = itens[k];
    const trechos = trechosMantidos(item.inicio, item.fim, item.cortes);
    if (!trechos.length) {
      this.carregarItem(k + 1);
      return;
    }
    this.tocandoIndice.set(k);
    const url = this.agente.urlProxy(item.clipeId);
    const comecar = () => {
      v.currentTime = trechos[0][0];
      void v.play();
      cancelAnimationFrame(this.raf);
      this.raf = requestAnimationFrame(() => this.acompanhar(k));
    };
    if (v.src !== url) {
      v.src = url;
      v.addEventListener('loadedmetadata', comecar, { once: true });
    } else {
      comecar();
    }
  }

  private acompanhar(k: number): void {
    const v = this.player()?.nativeElement;
    const item = this.edicao.sequencia()[k];
    if (!v || !item || this.tocandoIndice() !== k) return;

    const t = v.currentTime;
    const trechos = trechosMantidos(item.inicio, item.fim, item.cortes);
    const atual = trechos.findIndex(([a, b]) => t >= a - 0.05 && t < b);
    if (atual === -1 || t >= trechos[atual][1] - 0.02) {
      const proximo = trechos.find(([a]) => a > t + 0.01);
      if (proximo) v.currentTime = proximo[0];
      else {
        this.carregarItem(k + 1);
        return;
      }
    }

    // Tempo na sequência = início do item + o que já tocou dele
    let dentro = 0;
    for (const [a, b] of trechos) {
      if (t >= b) dentro += b - a;
      else if (t > a) dentro += t - a;
    }
    this.tempoSequencia.set(this.inicioDosItens()[k] + dentro);

    // Continua observando mesmo pausado (o usuário pode retomar pelo vídeo)
    this.raf = requestAnimationFrame(() => this.acompanhar(k));
  }

  posicaoCursor(): number {
    const total = this.edicao.duracaoTotal() || 1;
    return Math.min(100, (this.tempoSequencia() / total) * 100);
  }
}
