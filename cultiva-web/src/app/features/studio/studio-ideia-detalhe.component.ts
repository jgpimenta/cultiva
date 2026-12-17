import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { StudioService } from '../../core/services/studio.service';
import {
  FORMATOS,
  PROPORCOES,
  Rotulo,
  STATUS_IDEIA,
  STATUS_VIDEO,
  StudioIdeia,
  StudioVideoResumo,
  StudioVideoTipo,
  TIPOS_VIDEO,
  listaTags,
  rotulo,
  utc,
} from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI } from '../../shared/ui/cv-ui';
import { StudioGravacoesComponent } from './studio-gravacoes.component';

@Component({
  selector: 'app-studio-ideia-detalhe',
  standalone: true,
  imports: [
    DatePipe,
    RouterLink,
    FormsModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    ...CV_UI,
    StudioGravacoesComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-ideia-detalhe.component.html',
  styleUrl: './studio-ideia-detalhe.component.scss',
})
export class StudioIdeiaDetalheComponent implements OnInit {
  private readonly studio = inject(StudioService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly Tipo = StudioVideoTipo;
  readonly utc = utc;

  readonly ideia = signal<StudioIdeia | null>(null);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);

  // Novo vídeo (formulário em linha)
  readonly criandoTipo = signal<StudioVideoTipo | null>(null);
  readonly salvandoVideo = signal(false);
  novoTitulo = '';
  novaOrigemId: string | null = null;

  readonly videos = computed(() => this.ideia()?.videos ?? []);
  readonly longos = computed(() => this.videos().filter((v) => v.tipo === StudioVideoTipo.Longo));
  readonly shorts = computed(() => this.videos().filter((v) => v.tipo === StudioVideoTipo.Short));
  readonly tags = computed(() => listaTags(this.ideia()?.tags));

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.carregando.set(true);
    this.studio.obterIdeia(id).subscribe({
      next: (ideia) => {
        this.ideia.set(ideia);
        this.carregando.set(false);
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar a ideia.'));
        this.carregando.set(false);
      },
    });
  }

  editar(): void {
    this.router.navigate(['/studio/ideias/editar', this.ideia()!.id]);
  }

  excluir(): void {
    const ideia = this.ideia()!;
    const total = this.videos().length;
    const aviso = total > 0 ? ` e os ${total} vídeo(s) dela` : '';
    if (!confirm(`Excluir a ideia "${ideia.titulo}"${aviso}?`)) return;

    this.studio.excluirIdeia(ideia.id).subscribe({
      next: () => this.router.navigate(['/studio']),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível excluir a ideia.')),
    });
  }

  iniciarNovoVideo(tipo: StudioVideoTipo): void {
    const ideia = this.ideia()!;
    const numero = tipo === StudioVideoTipo.Short ? this.shorts().length + 1 : this.longos().length + 1;
    this.novoTitulo =
      tipo === StudioVideoTipo.Longo
        ? numero === 1 ? ideia.titulo : `${ideia.titulo} (parte ${numero})`
        : `Short ${numero}: ${ideia.titulo}`;
    this.novaOrigemId = tipo === StudioVideoTipo.Short ? (this.longos()[0]?.id ?? null) : null;
    this.criandoTipo.set(tipo);
  }

  cancelarNovoVideo(): void {
    this.criandoTipo.set(null);
  }

  criarVideo(): void {
    const tipo = this.criandoTipo();
    if (tipo === null || !this.novoTitulo.trim()) return;

    this.salvandoVideo.set(true);
    this.studio
      .criarVideo(this.ideia()!.id, {
        tipo,
        titulo: this.novoTitulo.trim(),
        videoOrigemId: tipo === StudioVideoTipo.Short ? this.novaOrigemId : null,
        proporcao: null,
      })
      .subscribe({
        next: (video) => this.router.navigate(['/studio/videos', video.id]),
        error: (err) => {
          this.salvandoVideo.set(false);
          this.erro.set(mensagemDeErro(err, 'Não foi possível criar o vídeo.'));
        },
      });
  }

  abrirVideo(id: string): void {
    this.router.navigate(['/studio/videos', id]);
  }

  statusIdeia(): Rotulo<number> {
    return rotulo(STATUS_IDEIA, this.ideia()!.status);
  }

  formato(): Rotulo<number> {
    return rotulo(FORMATOS, this.ideia()!.formato);
  }

  statusVideo(v: StudioVideoResumo): Rotulo<number> {
    return rotulo(STATUS_VIDEO, v.status);
  }

  tipoVideo(v: StudioVideoResumo): Rotulo<number> {
    return rotulo(TIPOS_VIDEO, v.tipo);
  }

  proporcao(v: StudioVideoResumo): Rotulo<number> {
    return rotulo(PROPORCOES, v.proporcao);
  }

  estrelas(prioridade: number): string {
    return '★'.repeat(prioridade) + '☆'.repeat(5 - prioridade);
  }
}
