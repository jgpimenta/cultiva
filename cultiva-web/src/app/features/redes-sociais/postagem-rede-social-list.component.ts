import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatMenuModule } from '@angular/material/menu';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatSelectModule } from '@angular/material/select';
import { MatInputModule } from '@angular/material/input';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatPaginatorIntl, MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { PostagemRedeSocialService } from '../../core/services/postagem-rede-social.service';
import { ProjetoService } from '../../core/services/projeto.service';
import { FuncaoNoProjeto, Projeto, podeEditarPostagens, podeExcluirPostagens } from '../../core/models/projeto.model';
import {
  PostagemRedeSocial,
  RedeSocial,
  FormatoPostagem,
  StatusPostagem
} from '../../core/models/postagem-rede-social.model';

interface OpcaoFiltro {
  valor: number;
  texto: string;
}

interface FiltroPostagem {
  redeSocial?: RedeSocial;
  formatoDaPostagem?: FormatoPostagem;
  status?: StatusPostagem;
  titulo?: string;
  projetoId?: string;
}

/** Textos do paginador do Angular Material em português. */
function paginadorEmPortugues(): MatPaginatorIntl {
  const intl = new MatPaginatorIntl();
  intl.itemsPerPageLabel = 'Itens por página:';
  intl.firstPageLabel = 'Primeira página';
  intl.lastPageLabel = 'Última página';
  intl.nextPageLabel = 'Próxima página';
  intl.previousPageLabel = 'Página anterior';
  intl.getRangeLabel = (pagina, tamanho, total) => {
    if (total === 0) {
      return '0 de 0';
    }
    const inicio = pagina * tamanho;
    const fim = Math.min(inicio + tamanho, total);
    return `${inicio + 1} – ${fim} de ${total}`;
  };
  return intl;
}

@Component({
  selector: 'app-postagem-rede-social-list',
  standalone: true,
  imports: [
    CommonModule,
    RouterModule,
    FormsModule,
    MatTableModule,
    MatSortModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatSelectModule,
    MatInputModule,
    MatFormFieldModule,
    MatProgressSpinnerModule,
    MatTooltipModule,
    MatPaginatorModule,
    MatMenuModule
  ],
  providers: [{ provide: MatPaginatorIntl, useFactory: paginadorEmPortugues }],
  templateUrl: './postagem-rede-social-list.component.html',
  styleUrls: ['./postagem-rede-social-list.component.scss']
})
export class PostagemRedeSocialListComponent implements OnInit {
  postagens: PostagemRedeSocial[] = [];
  projetos: Projeto[] = [];
  mapaProjetos = new Map<string, string>();
  /** Função do usuário em cada projeto, para mostrar só as ações permitidas. */
  mapaFuncoes = new Map<string, FuncaoNoProjeto | null>();

  /** Pode criar postagem se puder editar postagens em pelo menos um projeto. */
  get podeCriarPostagem(): boolean {
    return [...this.mapaFuncoes.values()].some((f) => podeEditarPostagens(f));
  }

  podeEditar(p: PostagemRedeSocial): boolean {
    return podeEditarPostagens(this.mapaFuncoes.get(p.projetoId));
  }

  podeExcluir(p: PostagemRedeSocial): boolean {
    return podeExcluirPostagens(this.mapaFuncoes.get(p.projetoId));
  }
  colunasExibidas: string[] = [
    'dtCriacao',
    'dtPublicacao',
    'projetoId',
    'redeSocial',
    'formatoDaPostagem',
    'titulo',
    'temaPauta',
    'status',
    'acoes'
  ];

  filtro: FiltroPostagem = {};
  carregando = false;

  paginaAtual = 0;
  tamanhoPagina = 10;

  /** Só as postagens da página atual; a lista completa continua em `postagens`. */
  get postagensDaPagina(): PostagemRedeSocial[] {
    const inicio = this.paginaAtual * this.tamanhoPagina;
    return this.postagens.slice(inicio, inicio + this.tamanhoPagina);
  }

  mudarPagina(evento: PageEvent): void {
    this.paginaAtual = evento.pageIndex;
    this.tamanhoPagina = evento.pageSize;
  }

  ordenacaoAtual: Sort = { active: 'dtPublicacao', direction: 'desc' };

  redes: OpcaoFiltro[] = [
    { valor: RedeSocial.YouTube, texto: 'YouTube' },
    { valor: RedeSocial.Instagram, texto: 'Instagram' },
    { valor: RedeSocial.X, texto: 'X' },
    { valor: RedeSocial.TikTok, texto: 'TikTok' },
    { valor: RedeSocial.Facebook, texto: 'Facebook' },
    { valor: RedeSocial.LinkedIn, texto: 'LinkedIn' },
    { valor: RedeSocial.Outro, texto: 'Outro' }
  ];

  iconeRede(redeSocial: RedeSocial): string {
    const icones: Record<number, string> = {
      [RedeSocial.YouTube]: 'fa-brands fa-3x fa-youtube',
      [RedeSocial.Instagram]: 'fa-brands fa-3x fa-instagram',
      [RedeSocial.X]: 'fa-brands fa-3x fa-x-twitter',
      [RedeSocial.TikTok]: 'fa-brands fa-3x fa-tiktok',
      [RedeSocial.Facebook]: 'fa-brands fa-3x fa-facebook',
      [RedeSocial.LinkedIn]: 'fa-brands fa-3x fa-linkedin',
      [RedeSocial.Outro]: 'fa-solid fa-3x fa-lightbulb'
    };
    return icones[redeSocial] ?? 'fa-hashtag';
  }

  formatosPostagem: OpcaoFiltro[] = [
    { valor: FormatoPostagem.Video, texto: 'Longo' },
    { valor: FormatoPostagem.Reels, texto: 'Reels' },
    { valor: FormatoPostagem.Carrosel, texto: 'Carrossel' },
    { valor: FormatoPostagem.Story, texto: 'Story' },
    { valor: FormatoPostagem.Shorts, texto: 'Shorts' },
    { valor: FormatoPostagem.Live, texto: 'Live' },
    { valor: FormatoPostagem.Foto, texto: 'Foto' },
    { valor: FormatoPostagem.Outro, texto: 'Outro' }
  ];

  statusList: OpcaoFiltro[] = [
    { valor: StatusPostagem.Ideia, texto: 'Ideia' },
    { valor: StatusPostagem.Planejado, texto: 'Planejado' },
    { valor: StatusPostagem.EmProducao, texto: 'Em Produção' },
    { valor: StatusPostagem.AguardandoAprovacao, texto: 'Aguardando Aprovação' },
    { valor: StatusPostagem.Aprovado, texto: 'Aprovado' },
    { valor: StatusPostagem.Agendado, texto: 'Agendado' },
    { valor: StatusPostagem.Publicado, texto: 'Publicado' },
    { valor: StatusPostagem.Cancelado, texto: 'Cancelado' }
  ];

  /** Status que pintam a linha no celular (Publicado fica sem cor). */
  get statusComCor(): OpcaoFiltro[] {
    return this.statusList.filter((s) => s.valor !== StatusPostagem.Publicado);
  }

  constructor(
    private postagemService: PostagemRedeSocialService,
    private projetoService: ProjetoService,
    private cdr: ChangeDetectorRef
) {}

  ngOnInit(): void {
    this.carregarProjetos();
    this.carregarPostagens();
  }

  carregarProjetos(): void {
    this.projetoService.listar().subscribe({
      next: (projetos) => {
        this.mapaProjetos = new Map(projetos.map(p => [p.id, p.titulo]));
        this.mapaFuncoes = new Map(projetos.map(p => [p.id, p.minhaFuncao ?? null]));
        this.projetos = projetos;
        this.cdr.detectChanges();
      },
      error: (err) => console.error('Erro ao carregar projetos:', err)
    });
  }

  labelProjeto(projetoId: string): string {
    return this.mapaProjetos.get(projetoId) ?? 'Projeto não encontrado';
  }

  carregarPostagens(): void {
    this.carregando = true;
    this.postagemService
      .pesquisar({
        redeSocial: this.filtro.redeSocial,
        status: this.filtro.status,
        formatoDaPostagem: this.filtro.formatoDaPostagem,
        projetoId: this.filtro.projetoId
      })
      .subscribe({
        next: (dados) => {
          let resultado = dados;
          if (this.filtro.titulo) {
            const termo = this.filtro.titulo.toLowerCase();
            resultado = resultado.filter(p => p.titulo.toLowerCase().includes(termo));
          }
          this.postagens = resultado;
          this.aplicarOrdenacao();
          // Depois de excluir, a última página pode ter ficado vazia
          const ultimaPagina = Math.max(0, Math.ceil(resultado.length / this.tamanhoPagina) - 1);
          this.paginaAtual = Math.min(this.paginaAtual, ultimaPagina);
          this.carregando = false;
          this.cdr.detectChanges();
        },
        error: () => {
          this.carregando = false;
          this.cdr.detectChanges();
        }
      });
  }

  aplicarFiltros(): void {
    this.paginaAtual = 0;
    this.carregarPostagens();
  }

  limparFiltros(): void {
    this.filtro = {};
    this.paginaAtual = 0;
    this.carregarPostagens();
  }

  ordenar(sort: Sort): void {
    this.ordenacaoAtual = sort;
    this.paginaAtual = 0;
    this.aplicarOrdenacao();
  }


  private aplicarOrdenacao(): void {
    const { active, direction } = this.ordenacaoAtual;

    if (!active || !direction) {
      return;
    }

    const dados = [...this.postagens];
    const dir = direction === 'asc' ? 1 : -1;

    this.postagens = dados.sort((a, b) => {
      const valorA = (a as any)[active];
      const valorB = (b as any)[active];

      const aVazio = valorA === null || valorA === undefined || valorA === '';
      const bVazio = valorB === null || valorB === undefined || valorB === '';

      if (aVazio && bVazio) return 0;
      if (aVazio) return 1;
      if (bVazio) return -1;

      if (active === 'dtPublicacao' || active === 'dtCriacao') {
        return (new Date(valorA).getTime() - new Date(valorB).getTime()) * dir;
      }

      if (valorA < valorB) return -1 * dir;
      if (valorA > valorB) return 1 * dir;
      return 0;
    });
  }

  excluir(id: string): void {
    if (!confirm('Deseja realmente excluir esta postagem?')) {
      return;
    }
    this.postagemService.deletar(id).subscribe(() => this.carregarPostagens());
  }

  labelRede(rede: RedeSocial): string {
    return this.redes.find(r => r.valor === rede)?.texto ?? '';
  }

  labelFormato(formato: FormatoPostagem): string {
    return this.formatosPostagem.find(t => t.valor === formato)?.texto ?? '';
  }

  labelStatus(status: StatusPostagem): string {
    return this.statusList.find(s => s.valor === status)?.texto ?? '';
  }

  corStatus(status: StatusPostagem): string {
    switch (status) {
      case StatusPostagem.Ideia: return 'status-ideia';
      case StatusPostagem.Planejado: return 'status-planejado';
      case StatusPostagem.EmProducao: return 'status-emproducao';
      case StatusPostagem.AguardandoAprovacao: return 'status-aguardando';
      case StatusPostagem.Aprovado: return 'status-aprovado';
      case StatusPostagem.Agendado: return 'status-agendado';
      case StatusPostagem.Publicado: return 'status-publicado';
      case StatusPostagem.Cancelado: return 'status-cancelado';
      default: return 'status-padrao';
    }
  }

  isDataFutura(data: string | Date, status: StatusPostagem): boolean {
    if (!data) return false;
    
    const dataPublicacao = new Date(data);
    const hoje = new Date();
    hoje.setHours(0, 0, 0, 0);

    return dataPublicacao > hoje && status !== StatusPostagem.Publicado 
  }
}