import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { CdkDragDrop, DragDropModule } from '@angular/cdk/drag-drop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { StudioService } from '../../core/services/studio.service';
import {
  FORMATOS,
  Rotulo,
  STATUS_IDEIA,
  StudioIdeia,
  StudioIdeiaStatus,
  listaTags,
  rotulo,
} from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI, CvOpcao } from '../../shared/ui/cv-ui';
import { StudioAgenteIndicadorComponent } from './studio-agente-indicador.component';

type Visao = 'quadro' | 'lista';

/** Colunas do quadro (Arquivada fica fora, com filtro próprio). */
const COLUNAS = [
  StudioIdeiaStatus.Ideia,
  StudioIdeiaStatus.Aprovada,
  StudioIdeiaStatus.EmProducao,
  StudioIdeiaStatus.Publicada,
];

@Component({
  selector: 'app-studio-ideias',
  standalone: true,
  imports: [NgTemplateOutlet, RouterLink, StudioAgenteIndicadorComponent, DragDropModule, MatButtonModule, MatIconModule, MatMenuModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-ideias.component.html',
  styleUrl: './studio-ideias.component.scss',
})
export class StudioIdeiasComponent implements OnInit {
  private readonly studio = inject(StudioService);
  private readonly router = inject(Router);

  readonly ideias = signal<StudioIdeia[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly visao = signal<Visao>('quadro');
  readonly busca = signal('');
  readonly mostrarArquivadas = signal(false);

  readonly opcoesVisao: CvOpcao[] = [
    { valor: 'quadro', texto: 'Quadro' },
    { valor: 'lista', texto: 'Lista' },
  ];

  readonly statusTodos = STATUS_IDEIA;

  readonly total = computed(() => this.ideias().filter((i) => i.status !== StudioIdeiaStatus.Arquivada).length);
  readonly emProducao = computed(() => this.ideias().filter((i) => i.status === StudioIdeiaStatus.EmProducao).length);
  readonly publicadas = computed(() => this.ideias().filter((i) => i.status === StudioIdeiaStatus.Publicada).length);
  readonly totalVideos = computed(() => this.ideias().reduce((s, i) => s + i.totalLongos + i.totalShorts, 0));
  readonly totalArquivadas = computed(
    () => this.ideias().filter((i) => i.status === StudioIdeiaStatus.Arquivada).length,
  );

  /** Ideias que passam na busca (título, local, tags, descrição). */
  readonly filtradas = computed(() => {
    const termo = normalizar(this.busca());
    if (!termo) return this.ideias();
    return this.ideias().filter((i) =>
      normalizar([i.titulo, i.local, i.tags, i.descricao].filter(Boolean).join(' ')).includes(termo),
    );
  });

  readonly colunas = computed(() => {
    const statusVisiveis = this.mostrarArquivadas() ? [...COLUNAS, StudioIdeiaStatus.Arquivada] : COLUNAS;
    return statusVisiveis.map((status) => ({
      status,
      rotulo: rotulo(STATUS_IDEIA, status),
      ideias: this.filtradas().filter((i) => i.status === status),
    }));
  });

  readonly lista = computed(() =>
    this.filtradas().filter((i) => this.mostrarArquivadas() || i.status !== StudioIdeiaStatus.Arquivada),
  );

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.erro.set(null);
    this.studio.listarIdeias().subscribe({
      next: (lista) => {
        this.ideias.set(lista);
        this.carregando.set(false);
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar as ideias.'));
        this.carregando.set(false);
      },
    });
  }

  novaIdeia(): void {
    this.router.navigate(['/studio/ideias/nova']);
  }

  abrir(id: string): void {
    this.router.navigate(['/studio/ideias', id]);
  }

  editar(id: string): void {
    this.router.navigate(['/studio/ideias/editar', id]);
  }

  aoMudarVisao(valor: string): void {
    this.visao.set(valor as Visao);
  }

  aoBuscar(evento: Event): void {
    this.busca.set((evento.target as HTMLInputElement).value);
  }

  /** Arrastou um cartão para outra coluna. */
  aoSoltar(evento: CdkDragDrop<StudioIdeiaStatus>): void {
    if (evento.previousContainer === evento.container) return;
    const ideia = evento.item.data as StudioIdeia;
    this.mover(ideia, evento.container.data);
  }

  mover(ideia: StudioIdeia, status: StudioIdeiaStatus): void {
    if (ideia.status === status) return;
    const anterior = ideia.status;

    // Otimista: move já na tela e desfaz se a API recusar
    this.trocarStatusLocal(ideia.id, status);
    this.studio.alterarStatusIdeia(ideia.id, status).subscribe({
      error: (err) => {
        this.trocarStatusLocal(ideia.id, anterior);
        this.erro.set(mensagemDeErro(err, 'Não foi possível mudar o status da ideia.'));
      },
    });
  }

  excluir(ideia: StudioIdeia): void {
    const videos = ideia.totalLongos + ideia.totalShorts;
    const aviso = videos > 0 ? ` e os ${videos} vídeo(s) dela` : '';
    if (!confirm(`Excluir a ideia "${ideia.titulo}"${aviso}?`)) return;

    this.studio.excluirIdeia(ideia.id).subscribe({
      next: () => this.ideias.update((l) => l.filter((i) => i.id !== ideia.id)),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível excluir a ideia.')),
    });
  }

  formato(ideia: StudioIdeia): Rotulo<number> {
    return rotulo(FORMATOS, ideia.formato);
  }

  status(ideia: StudioIdeia): Rotulo<number> {
    return rotulo(STATUS_IDEIA, ideia.status);
  }

  tags(ideia: StudioIdeia): string[] {
    return listaTags(ideia.tags);
  }

  estrelas(prioridade: number): string {
    return '★'.repeat(prioridade) + '☆'.repeat(5 - prioridade);
  }

  private trocarStatusLocal(id: string, status: StudioIdeiaStatus): void {
    this.ideias.update((lista) => lista.map((i) => (i.id === id ? { ...i, status } : i)));
  }
}

function normalizar(texto: string): string {
  return texto
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .trim();
}
