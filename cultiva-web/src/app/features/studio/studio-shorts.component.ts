import { ChangeDetectionStrategy, Component, ElementRef, OnDestroy, OnInit, inject, signal, viewChild } from '@angular/core';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { StudioService } from '../../core/services/studio.service';
import { StudioAgenteService } from '../../core/services/studio-agente.service';
import { StudioShortSugestao, formatarDuracao } from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI } from '../../shared/ui/cv-ui';
import { StudioEdicaoStore } from './studio-edicao.store';

/** A IA lê a transcrição dos clipes e sugere trechos que funcionam sozinhos como short. */
@Component({
  selector: 'app-studio-shorts',
  standalone: true,
  imports: [MatButtonModule, MatIconModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-shorts.component.html',
  styleUrl: './studio-shorts.component.scss',
})
export class StudioShortsComponent implements OnInit, OnDestroy {
  private readonly studio = inject(StudioService);
  private readonly router = inject(Router);
  readonly edicao = inject(StudioEdicaoStore);
  readonly agente = inject(StudioAgenteService);

  private readonly player = viewChild<ElementRef<HTMLVideoElement>>('player');

  readonly formatarDuracao = formatarDuracao;
  readonly sugestoes = signal<StudioShortSugestao[]>([]);
  readonly gerando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly criados = signal<Record<number, string>>({});
  readonly criando = signal<number | null>(null);
  readonly vendo = signal<number | null>(null);
  private pararEm: number | null = null;

  ngOnInit(): void {
    this.agente.acompanhar();
  }

  ngOnDestroy(): void {
    this.agente.parar();
  }

  sugerir(): void {
    this.gerando.set(true);
    this.erro.set(null);
    this.studio.sugerirShorts(this.edicao.video()!.id).subscribe({
      next: (s) => {
        this.sugestoes.set(s);
        this.criados.set({});
        this.vendo.set(null);
        this.gerando.set(false);
      },
      error: (err) => {
        this.gerando.set(false);
        this.erro.set(mensagemDeErro(err, 'A IA não conseguiu sugerir shorts.'));
      },
    });
  }

  ver(k: number): void {
    this.vendo.set(k);
    const s = this.sugestoes()[k];
    // espera o <video> aparecer
    setTimeout(() => {
      const v = this.player()?.nativeElement;
      if (!v) return;
      const url = this.agente.urlProxy(s.clipeId);
      const tocar = () => {
        v.currentTime = s.inicio;
        this.pararEm = s.fim;
        void v.play();
      };
      if (v.src !== url) {
        v.src = url;
        v.addEventListener('loadedmetadata', tocar, { once: true });
      } else tocar();
    });
  }

  aoAtualizarTempo(): void {
    const v = this.player()?.nativeElement;
    if (v && this.pararEm !== null && v.currentTime >= this.pararEm) {
      v.pause();
      this.pararEm = null;
    }
  }

  criar(k: number): void {
    const s = this.sugestoes()[k];
    this.criando.set(k);
    this.studio
      .aceitarShort(this.edicao.video()!.id, { clipeId: s.clipeId, inicio: s.inicio, fim: s.fim, titulo: s.titulo })
      .subscribe({
        next: (v) => {
          this.criando.set(null);
          this.criados.update((m) => ({ ...m, [k]: v.id }));
        },
        error: (err) => {
          this.criando.set(null);
          this.erro.set(mensagemDeErro(err, 'Não foi possível criar o short.'));
        },
      });
  }

  abrir(id: string): void {
    void this.router.navigate(['/studio/videos', id]);
  }
}
