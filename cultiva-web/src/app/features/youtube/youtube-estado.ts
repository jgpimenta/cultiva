import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { forkJoin } from 'rxjs';
import { YoutubeService } from '../../core/services/youtube.service';
import { YoutubeConta, YoutubeVideo } from '../../core/models/youtube.model';

/**
 * Estado da tela do YouTube de um projeto, compartilhado entre a página
 * e as abas (longos e shorts). Fornecido pelo YoutubePaginaComponent.
 */
@Injectable()
export class YoutubeEstado {
  private readonly api = inject(YoutubeService);

  readonly projetoId = signal<string | null>(null);
  readonly conta = signal<YoutubeConta | null>(null);
  readonly videos = signal<YoutubeVideo[]>([]);
  readonly carregando = signal(false);
  readonly erro = signal<string | null>(null);

  readonly longos = computed(() => this.videos().filter((v) => !v.ehShort));
  readonly shorts = computed(() => this.videos().filter((v) => v.ehShort));

  carregar(projetoId: string): void {
    this.projetoId.set(projetoId);
    this.carregando.set(true);
    this.erro.set(null);

    forkJoin({ conta: this.api.obterConta(projetoId), videos: this.api.listarVideos(projetoId) }).subscribe({
      next: ({ conta, videos }) => {
        if (this.projetoId() !== projetoId) return;
        this.conta.set(conta);
        this.videos.set(videos);
        this.carregando.set(false);
      },
      error: (e: HttpErrorResponse) => {
        this.conta.set(null);
        this.videos.set([]);
        this.erro.set(e.error?.message ?? 'Não foi possível carregar os dados do YouTube.');
        this.carregando.set(false);
      },
    });
  }

  recarregar(): void {
    const id = this.projetoId();
    if (id) this.carregar(id);
  }
}
