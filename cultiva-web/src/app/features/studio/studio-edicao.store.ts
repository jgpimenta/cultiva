import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, forkJoin, map, of, tap } from 'rxjs';
import { StudioService } from '../../core/services/studio.service';
import {
  StudioClipe,
  StudioClipeClassificacao,
  StudioClipeDetalhe,
  StudioPapel,
  StudioProporcao,
  StudioSequenciaItem,
  StudioVideo,
  StudioVideoTipo,
  arred,
  cortesAutomaticos,
  duracaoMantida,
} from '../../core/models/studio.model';

/**
 * Estado da edição de um vídeo, compartilhado pelas abas Decupagem, Sequência, Exportar e Shorts.
 * Fornecido pelo StudioVideoComponent (uma instância por vídeo aberto).
 */
@Injectable()
export class StudioEdicaoStore {
  private readonly studio = inject(StudioService);

  readonly video = signal<StudioVideo | null>(null);
  readonly clipes = signal<StudioClipe[]>([]);
  readonly sequencia = signal<StudioSequenciaItem[]>([]);
  readonly alterada = signal(false);
  readonly carregado = signal(false);
  readonly salvando = signal(false);
  readonly limiar = signal(0.6);
  readonly respiro = signal(0.15);

  private readonly detalhes = signal<Record<string, StudioClipeDetalhe>>({});

  readonly vertical = computed(() => this.video()?.proporcao === StudioProporcao.Vertical9x16);
  readonly ehShort = computed(() => this.video()?.tipo === StudioVideoTipo.Short);
  readonly duracaoTotal = computed(() => this.sequencia().reduce((s, i) => s + duracaoMantida(i), 0));
  readonly clipesPorId = computed(() => new Map(this.clipes().map((c) => [c.id, c])));
  readonly clipesNaSequencia = computed(() => new Set(this.sequencia().map((i) => i.clipeId)));

  /** Carrega clipes da ideia, sequência salva e regras de corte. */
  carregar(video: StudioVideo): Observable<void> {
    this.video.set(video);
    return forkJoin({
      clipes: this.studio.listarClipes(video.ideiaId),
      sequencia: this.studio.obterSequencia(video.id),
      config: this.studio.obterConfiguracao(),
    }).pipe(
      tap(({ clipes, sequencia, config }) => {
        this.clipes.set(clipes);
        this.sequencia.set(sequencia);
        this.limiar.set(config.limiarSilencio);
        this.respiro.set(config.respiro);
        this.alterada.set(false);
        this.carregado.set(true);
      }),
      map(() => undefined),
    );
  }

  recarregarClipes(): Observable<void> {
    const v = this.video();
    if (!v) return of(undefined);
    this.detalhes.set({});
    return this.studio.listarClipes(v.ideiaId).pipe(
      tap((c) => this.clipes.set(c)),
      map(() => undefined),
    );
  }

  detalheEmCache(id: string): StudioClipeDetalhe | undefined {
    return this.detalhes()[id];
  }

  obterDetalhe(id: string): Observable<StudioClipeDetalhe> {
    const cache = this.detalhes()[id];
    if (cache) return of(cache);
    return this.studio.obterClipe(id).pipe(tap((d) => this.detalhes.update((m) => ({ ...m, [id]: d }))));
  }

  atualizarClipe(id: string, classificacao: StudioClipeClassificacao, nota: number | null, observacao: string | null): Observable<StudioClipe> {
    return this.studio.atualizarClipe(id, { classificacao, nota, observacao }).pipe(
      tap((c) => {
        this.clipes.update((l) => l.map((x) => (x.id === id ? { ...x, ...c, previa: x.previa } : x)));
        this.detalhes.update((m) => (m[id] ? { ...m, [id]: { ...m[id], ...c } } : m));
      }),
    );
  }

  /** Adiciona um trecho na sequência, já com os cortes automáticos se for fala. */
  adicionar(clipe: StudioClipe, inicio: number, fim: number, papel: StudioPapel, autoLimpar: boolean): void {
    const detalhe = this.detalhes()[clipe.id];
    const cortes = autoLimpar && detalhe ? cortesAutomaticos(detalhe, inicio, fim, this.limiar(), this.respiro()) : [];
    const item: StudioSequenciaItem = {
      id: null,
      clipeId: clipe.id,
      ordem: this.sequencia().length + 1,
      inicio: arred(inicio),
      fim: arred(fim),
      cortes,
      papel,
      enquadramentoX: null,
      rotulo: null,
      clipeNome: clipe.nomeArquivo,
      clipeLargura: clipe.largura,
      clipeAltura: clipe.altura,
    };
    // Hook entra no começo; o resto no fim
    this.sequencia.update((l) => (papel === StudioPapel.Hook ? [item, ...l] : [...l, item]));
    this.alterada.set(true);
  }

  atualizarItem(indice: number, mudanca: Partial<StudioSequenciaItem>): void {
    this.sequencia.update((l) => l.map((x, k) => (k === indice ? { ...x, ...mudanca } : x)));
    this.alterada.set(true);
  }

  remover(indice: number): void {
    this.sequencia.update((l) => l.filter((_, k) => k !== indice));
    this.alterada.set(true);
  }

  mover(de: number, para: number): void {
    if (de === para) return;
    this.sequencia.update((l) => {
      const copia = [...l];
      const [x] = copia.splice(de, 1);
      copia.splice(para, 0, x);
      return copia;
    });
    this.alterada.set(true);
  }

  salvar(): Observable<StudioSequenciaItem[]> {
    const v = this.video()!;
    this.salvando.set(true);
    return this.studio.salvarSequencia(v.id, this.sequencia()).pipe(
      tap({
        next: (s) => {
          this.sequencia.set(s);
          this.alterada.set(false);
          this.salvando.set(false);
        },
        error: () => this.salvando.set(false),
      }),
    );
  }
}
