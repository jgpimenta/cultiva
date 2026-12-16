import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { ProjetoService } from '../../core/services/projeto.service';
import {
  FuncaoNoProjeto,
  NOMES_FUNCAO,
  Projeto,
  ProjetoStatus,
  TarefaPrioridade,
  TipoSegmento,
  podeEditarProjeto,
  podeExcluirProjeto,
} from '../../core/models/projeto.model';
import { CV_UI, CvOpcao, CvTone } from '../../shared/ui/cv-ui';

type FiltroStatus = 'todos' | 'andamento' | 'avaliacao' | 'concluidos' | 'cancelados';

@Component({
  selector: 'app-projeto-list',
  standalone: true,
  imports: [CommonModule, MatButtonModule, MatIconModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './projeto-list.component.html',
  styleUrl: './projeto-list.component.scss',
})
export class ProjetoListComponent implements OnInit {
  private readonly projetoService = inject(ProjetoService);
  private readonly router = inject(Router);

  readonly projetos = signal<Projeto[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly filtro = signal<FiltroStatus>('todos');

  readonly opcoesFiltro: CvOpcao[] = [
    { valor: 'todos', texto: 'Todos' },
    { valor: 'andamento', texto: 'Em andamento' },
    { valor: 'avaliacao', texto: 'Em avaliação' },
    { valor: 'concluidos', texto: 'Concluídos' },
    { valor: 'cancelados', texto: 'Cancelados' },
  ];

  readonly total = computed(() => this.projetos().length);
  readonly emAndamento = computed(() => this.contarStatus(ProjetoStatus.EmAndamento));
  readonly emAvaliacao = computed(() => this.contarStatus(ProjetoStatus.EmAvaliacao));
  readonly concluidos = computed(() => this.contarStatus(ProjetoStatus.Concluido));

  readonly projetosFiltrados = computed(() => {
    const filtro = this.filtro();
    return this.projetos().filter((p) => this.correspondeAoFiltro(p, filtro));
  });

  // Rótulos e tons (mapeados a partir dos enums do modelo)
  private readonly rotulosStatus: Record<number, string> = {
    [ProjetoStatus.Incluido]: 'Incluído',
    [ProjetoStatus.EmAvaliacao]: 'Em avaliação',
    [ProjetoStatus.Aprovado]: 'Aprovado',
    [ProjetoStatus.EmAndamento]: 'Em andamento',
    [ProjetoStatus.PrestacaoContas]: 'Prestação de contas',
    [ProjetoStatus.Concluido]: 'Concluído',
    [ProjetoStatus.Cancelado]: 'Cancelado',
  };

  private readonly tonsStatus: Record<number, CvTone> = {
    [ProjetoStatus.Incluido]: 'neutral',
    [ProjetoStatus.EmAvaliacao]: 'warning',
    [ProjetoStatus.Aprovado]: 'info',
    [ProjetoStatus.EmAndamento]: 'success',
    [ProjetoStatus.PrestacaoContas]: 'purple',
    [ProjetoStatus.Concluido]: 'neutral',
    [ProjetoStatus.Cancelado]: 'danger',
  };

  private readonly rotulosPrioridade: Record<number, string> = {
    [TarefaPrioridade.Baixa]: 'Baixa',
    [TarefaPrioridade.Media]: 'Média',
    [TarefaPrioridade.Alta]: 'Alta',
    [TarefaPrioridade.Critica]: 'Crítica',
  };

  private readonly tonsPrioridade: Record<number, CvTone> = {
    [TarefaPrioridade.Baixa]: 'neutral',
    [TarefaPrioridade.Media]: 'info',
    [TarefaPrioridade.Alta]: 'warning',
    [TarefaPrioridade.Critica]: 'danger',
  };

  private readonly rotulosSegmento: Record<number, string> = {
    [TipoSegmento.Musica]: 'Música',
    [TipoSegmento.Audiovisual]: 'Audiovisual',
    [TipoSegmento.ArtesVisuais]: 'Artes Visuais',
    [TipoSegmento.Literatura]: 'Literatura',
    [TipoSegmento.PatrimonioCultural]: 'Patrimônio Cultural',
    [TipoSegmento.Circo]: 'Circo',
    [TipoSegmento.Danca]: 'Dança',
    [TipoSegmento.Teatro]: 'Teatro',
    [TipoSegmento.Esporte]: 'Esporte',
    [TipoSegmento.Outro]: 'Outro',
  };

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.erro.set(null);

    this.projetoService.listar().subscribe({
      next: (lista) => {
        const ordenados = [...lista].sort(
          (a, b) => new Date(b.dtCriacao).getTime() - new Date(a.dtCriacao).getTime(),
        );
        this.projetos.set(ordenados);
        this.carregando.set(false);
      },
      error: (err) => {
        console.error('Erro ao carregar projetos:', err);
        this.erro.set('Não foi possível carregar os projetos.');
        this.carregando.set(false);
      },
    });
  }

  aoMudarFiltro(valor: string): void {
    this.filtro.set(valor as FiltroStatus);
  }

  novoProjeto(): void {
    this.router.navigate(['/projetos/novo']);
  }

  readonly funcaoProprietario = FuncaoNoProjeto.Proprietario;

  podeEditar(projeto: Projeto): boolean {
    return podeEditarProjeto(projeto.minhaFuncao);
  }

  podeExcluir(projeto: Projeto): boolean {
    return podeExcluirProjeto(projeto.minhaFuncao);
  }

  nomeFuncao(funcao: FuncaoNoProjeto): string {
    return NOMES_FUNCAO[funcao];
  }

  editarProjeto(id: string): void {
    this.router.navigate(['/projetos/editar', id]);
  }

  abrirYoutube(id: string): void {
    this.router.navigate(['/youtube', id, 'longos']);
  }

  excluirProjeto(id: string): void {
    if (!confirm('Deseja realmente excluir este projeto?')) return;

    this.projetoService.deletar(id).subscribe({
      next: () => this.carregar(),
      error: (err) => {
        console.error('Erro ao excluir projeto:', err);
        this.erro.set('Não foi possível excluir o projeto.');
      },
    });
  }

  labelStatus(status: ProjetoStatus): string {
    return this.rotulosStatus[status] ?? '';
  }

  toneStatus(status: ProjetoStatus): CvTone {
    return this.tonsStatus[status] ?? 'neutral';
  }

  labelPrioridade(prioridade: TarefaPrioridade): string {
    return this.rotulosPrioridade[prioridade] ?? '';
  }

  tonePrioridade(prioridade: TarefaPrioridade): CvTone {
    return this.tonsPrioridade[prioridade] ?? 'neutral';
  }

  labelSegmento(segmento: TipoSegmento): string {
    return this.rotulosSegmento[segmento] ?? '';
  }

  private contarStatus(status: ProjetoStatus): number {
    return this.projetos().filter((p) => p.status === status).length;
  }

  private correspondeAoFiltro(projeto: Projeto, filtro: FiltroStatus): boolean {
    switch (filtro) {
      case 'andamento': return projeto.status === ProjetoStatus.EmAndamento;
      case 'avaliacao': return projeto.status === ProjetoStatus.EmAvaliacao;
      case 'concluidos': return projeto.status === ProjetoStatus.Concluido;
      case 'cancelados': return projeto.status === ProjetoStatus.Cancelado;
      default: return true;
    }
  }
}
