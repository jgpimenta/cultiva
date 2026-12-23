import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { StudioService } from '../../core/services/studio.service';
import { StudioFase, StudioProducaoCriar, StudioProducaoResumo } from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI, CvOpcao } from '../../shared/ui/cv-ui';
import { usarCelular } from './studio-celular';
import { StudioDadosFormComponent } from './studio-dados-form.component';

/** Vídeos em andamento, com a próxima etapa de cada um. Os concluídos ficam atrás de um botão. */
@Component({
  selector: 'app-studio-quadro',
  standalone: true,
  imports: [DatePipe, RouterLink, MatButtonModule, MatIconModule, StudioDadosFormComponent, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-quadro.component.html',
  styleUrl: './studio-quadro.component.scss',
})
export class StudioQuadroComponent implements OnInit {
  private readonly studio = inject(StudioService);
  private readonly router = inject(Router);

  readonly Fase = StudioFase;
  readonly celular = usarCelular();
  readonly opcoesVisao: CvOpcao[] = [
    { valor: 'quadro', texto: 'Quadro' },
    { valor: 'lista', texto: 'Próximas tarefas' },
  ];

  readonly videos = signal<StudioProducaoResumo[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly visao = signal('quadro');
  readonly criando = signal(false);
  readonly salvando = signal(false);
  readonly mostrarArquivados = signal(false);

  readonly mostrarConcluidos = signal(false);

  /** Os botões contam só o que está escondido ou exibido por eles. */
  readonly totalArquivados = computed(() => this.videos().filter((v) => v.arquivada).length);
  readonly totalConcluidos = computed(() => this.videos().filter((v) => !v.etapaAtual && !v.arquivada).length);
  readonly visiveis = computed(() => {
    const lista = this.videos().filter((v) => (v.arquivada ? this.mostrarArquivados() : !!v.etapaAtual || this.mostrarConcluidos()));
    // Concluídos por último
    return [...lista.filter((v) => v.etapaAtual), ...lista.filter((v) => !v.etapaAtual)];
  });

  /** Celular: só os vídeos que faltam gravar, do mais próximo ao mais distante. */
  readonly paraGravar = computed(() =>
    this.videos()
      .filter((v) => v.gravacaoPendente && !v.arquivada)
      .sort((a, b) => (a.dataGravacao ?? '9999').localeCompare(b.dataGravacao ?? '9999')),
  );

  private readonly hoje = new Date().toLocaleDateString('sv-SE'); // aaaa-MM-dd no fuso local

  ngOnInit(): void {
    this.studio.listar().subscribe({
      next: (l) => {
        this.videos.set(l);
        this.carregando.set(false);
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar os vídeos.'));
        this.carregando.set(false);
      },
    });
  }

  criar(dto: StudioProducaoCriar): void {
    this.salvando.set(true);
    this.erro.set(null);
    this.studio.criar(dto).subscribe({
      next: (p) => this.router.navigate(['/studio/videos', p.id]),
      error: (err) => {
        this.salvando.set(false);
        this.erro.set(mensagemDeErro(err, 'Não foi possível criar o vídeo.'));
      },
    });
  }

  percentual(v: StudioProducaoResumo): number {
    return v.totalEtapas ? (100 * v.etapasProntas) / v.totalEtapas : 0;
  }

  /** Ainda é só uma ideia: nenhuma etapa concluída. */
  soIdeia(v: StudioProducaoResumo): boolean {
    return v.etapasProntas === 0 && v.faseAtual === StudioFase.Planejamento;
  }

  gravacaoAtrasada(v: StudioProducaoResumo): boolean {
    return !!v.dataGravacao && v.dataGravacao < this.hoje;
  }

  atrasado(v: StudioProducaoResumo): boolean {
    return !!v.etapaAtual && !!v.dataPublicacao && v.dataPublicacao < this.hoje;
  }
}
