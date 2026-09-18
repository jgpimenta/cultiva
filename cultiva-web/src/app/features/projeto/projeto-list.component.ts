import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { ProjetoService } from '../../core/services/projeto.service';
import { Projeto } from '../../core/models/projeto.model';

@Component({
  selector: 'app-projeto-list',
  standalone: true,
  imports: [CommonModule, MatTableModule, MatSortModule, MatButtonModule, MatIconModule],
  templateUrl: './projeto-list.component.html',
  styleUrls: ['./projeto-list.component.scss']
})
export class ProjetoListComponent implements OnInit {
  projetos: Projeto[] = [];
  colunasExibidas = ['titulo', 'segmento', 'status', 'prioridade', 'dtPrevistaInicio', 'acoes'];
  mensagemErro: string | null = null;

  constructor(
    private projetoService: ProjetoService,
    private router: Router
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
}