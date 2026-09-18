import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { ProjetoService } from '../../core/services/projeto.service';
import { Projeto } from '../../core/models/projeto.model';
import {
  ProjetoStatus,
  TarefaPrioridade,
  TipoSegmento
} from '../../core/models/projeto.model';

interface OpcaoFiltro {
  valor: number;
  texto: string;
}
@Component({
  selector: 'app-projeto-list',
  standalone: true,
  imports: [CommonModule, MatTableModule, MatSortModule, MatButtonModule, MatIconModule, MatChipsModule],
  templateUrl: './projeto-list.component.html',
  styleUrls: ['./projeto-list.component.scss']
})
export class ProjetoListComponent implements OnInit {
  projetos: Projeto[] = [];
  colunasExibidas = ['titulo', 'segmento', 'status', 'prioridade', 'dtPrevistaInicio', 'acoes'];
  mensagemErro: string | null = null;

  constructor(
    private projetoService: ProjetoService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.carregarProjetos();
  }

  carregarProjetos(): void {
    this.projetoService.listar().subscribe({
      next: (projetos) => {
        this.projetos = projetos.sort(
          (a, b) => new Date(b.dtCriacao).getTime() - new Date(a.dtCriacao).getTime()
        );
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Erro ao carregar projetos:', err);
        this.mensagemErro = 'Não foi possível carregar a lista de projetos.';
      }
    });
  }

  ordenar(sort: Sort): void {
    const dados = [...this.projetos];
    if (!sort.active || sort.direction === '') {
      this.projetos = dados;
      return;
    }

    this.projetos = dados.sort((a, b) => {
      const valorA = (a as any)[sort.active];
      const valorB = (b as any)[sort.active];
      const direcao = sort.direction === 'asc' ? 1 : -1;

      const aVazio = valorA === null || valorA === undefined || valorA === '';
      const bVazio = valorB === null || valorB === undefined || valorB === '';

      if (aVazio && bVazio) return 0;
      if (aVazio) return 1;
      if (bVazio) return -1;

      if (valorA < valorB) return -1 * direcao;
      if (valorA > valorB) return 1 * direcao;
      return 0;
    });
  }

  novoProjeto(): void {
    this.router.navigate(['/projetos/novo']);
  }

  editarProjeto(id: string): void {
    this.router.navigate(['/projetos/editar', id]);
  }

  excluirProjeto(id: string): void {
    if (!confirm('Deseja realmente excluir este projeto?')) return;

    this.projetoService.deletar(id).subscribe({
      next: () => this.carregarProjetos(),
      error: (err) => {
        console.error('Erro ao excluir projeto:', err);
        this.mensagemErro = 'Não foi possível excluir o projeto.';
      }
    });
  }

  prioridade: OpcaoFiltro[] = [
    { valor: TarefaPrioridade.Baixa, texto: 'Baixa' },
    { valor: TarefaPrioridade.Media, texto: 'Média' },
    { valor: TarefaPrioridade.Alta, texto: 'Alta' },
    { valor: TarefaPrioridade.Critica, texto: 'Crítica' }
  ];

  labelPrioridade(prioridade: TarefaPrioridade): string {
    return this.prioridade.find(s => s.valor === prioridade)?.texto ?? '';
  }

  segmento: OpcaoFiltro[] = [
    { valor: TipoSegmento.Musica, texto: 'Música' },
    { valor: TipoSegmento.Audiovisual, texto: 'Audiovisual' },
    { valor: TipoSegmento.ArtesVisuais, texto: 'Artes Visuais' },
    { valor: TipoSegmento.Literatura, texto: 'Literatura' },
    { valor: TipoSegmento.PatrimonioCultural, texto: 'Patrimônio Cultural' },
    { valor: TipoSegmento.Circo, texto: 'Circo' },
    { valor: TipoSegmento.Danca, texto: 'Dança' },
    { valor: TipoSegmento.Teatro, texto: 'Teatro' },
    { valor: TipoSegmento.Esporte, texto: 'Esporte' },
    { valor: TipoSegmento.Outro, texto: 'Outro' }
  ];

  labelSegmento(segmento: TipoSegmento): string {
    return this.segmento.find(s => s.valor === segmento)?.texto ?? '';
  }

  statusList: OpcaoFiltro[] = [
    { valor: ProjetoStatus.Incluido, texto: 'Ideia' },
    { valor: ProjetoStatus.EmAvaliacao, texto: 'Em Avaliação' },
    { valor: ProjetoStatus.Aprovado, texto: 'Aprovado' },
    { valor: ProjetoStatus.EmAndamento, texto: 'Em Andamento' },
    { valor: ProjetoStatus.PrestacaoContas, texto: 'Prestação de Contas' },
    { valor: ProjetoStatus.Concluido, texto: 'Concluído' },
    { valor: ProjetoStatus.Cancelado, texto: 'Cancelado' }
  ];

  labelStatus(status: ProjetoStatus): string {
    return this.statusList.find(s => s.valor === status)?.texto ?? '';
  }
  
  corStatus(status: ProjetoStatus): string {
    switch (status) {
      case ProjetoStatus.Incluido: return 'status-ideia';
      case ProjetoStatus.EmAvaliacao: return 'status-planejado';
      case ProjetoStatus.Aprovado: return 'status-aprovado';
      case ProjetoStatus.EmAndamento: return 'status-emandamento';
      case ProjetoStatus.PrestacaoContas: return 'status-prestacaocontas';
      case ProjetoStatus.Concluido: return 'status-concluido';
      case ProjetoStatus.Cancelado: return 'status-cancelado';
      default: return 'status-padrao';
    }
  }
}