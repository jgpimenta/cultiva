import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatSelectModule } from '@angular/material/select';
import { FormsModule } from '@angular/forms';
import { PostagemRedeSocialService } from '../../core/services/postagem-rede-social.service';
import {
  PostagemRedeSocial,
  RedeSocial,
  StatusPostagem
} from '../../core/models/postagem-rede-social.model';

@Component({
  selector: 'app-postagem-rede-social-list',
  standalone: true,
  imports: [
    CommonModule,
    RouterModule,
    FormsModule,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatSelectModule
  ],
  templateUrl: './postagem-rede-social-list.component.html',
  styleUrls: ['../../features/redes-sociais/postagem-rede-social-list.component.scss']
})
export class PostagemRedeSocialListComponent implements OnInit {
  postagens: PostagemRedeSocial[] = [];
  colunasExibidas: string[] = [
    'dtPublicacao',
    'redeSocial',
    'tipoConteudo',
    'titulo',
    'descricao',
    'status',
    'acoes'
  ];

  filtroRedeSocial?: RedeSocial;
  filtroStatus?: StatusPostagem;

  redeSocialEnum = RedeSocial;
  statusEnum = StatusPostagem;

  carregando = false;

  constructor(private postagemService: PostagemRedeSocialService) {}

  ngOnInit(): void {
    this.carregarPostagens();
  }

  carregarPostagens(): void {
    this.carregando = true;
    this.postagemService
      .pesquisar({
        redeSocial: this.filtroRedeSocial,
        status: this.filtroStatus
      })
      .subscribe({
        next: (dados) => {
          this.postagens = dados;
          this.carregando = false;
        },
        error: () => {
          this.carregando = false;
        }
      });
  }

  aplicarFiltros(): void {
    this.carregarPostagens();
  }

  excluir(id: string): void {
    if (!confirm('Deseja realmente excluir esta postagem?')) {
      return;
    }
    this.postagemService.deletar(id).subscribe(() => this.carregarPostagens());
  }

  nomeRedeSocial(rede: RedeSocial): string {
    return RedeSocial[rede];
  }

  nomeStatus(status: StatusPostagem): string {
    return StatusPostagem[status];
  }
}