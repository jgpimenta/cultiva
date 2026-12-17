import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatTabsModule } from '@angular/material/tabs';
import { StudioService } from '../../core/services/studio.service';
import {
  PROPORCOES,
  STATUS_VIDEO,
  StudioProporcao,
  StudioVideo,
  StudioVideoAtualizar,
  StudioVideoStatus,
  StudioVideoTipo,
  TIPOS_VIDEO,
  rotulo,
} from '../../core/models/studio.model';
import { deDataIso, mensagemDeErro, paraDataIso } from '../../core/models/viagem.model';
import { CV_UI } from '../../shared/ui/cv-ui';
import { StudioEdicaoStore } from './studio-edicao.store';
import { StudioRoteiroIaComponent, UsoTextoIa } from './studio-roteiro-ia.component';
import { StudioAgenteIndicadorComponent } from './studio-agente-indicador.component';
import { StudioDecupagemComponent } from './studio-decupagem.component';
import { StudioSequenciaComponent } from './studio-sequencia.component';
import { StudioExportarComponent } from './studio-exportar.component';
import { StudioShortsComponent } from './studio-shorts.component';

/** Ritmo médio de fala para estimar a duração do roteiro. */
const PALAVRAS_POR_MINUTO = 150;

type CampoRoteiro = 'roteiroHook' | 'roteiroDesenvolvimento' | 'roteiroCta' | 'roteiroFinalizacao';

interface BlocoRoteiro {
  campo: CampoRoteiro;
  titulo: string;
  icone: string;
  dica: string;
  linhas: number;
}

@Component({
  selector: 'app-studio-video',
  standalone: true,
  imports: [
    RouterLink,
    ReactiveFormsModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDatepickerModule,
    MatSlideToggleModule,
    MatTabsModule,
    ...CV_UI,
    StudioRoteiroIaComponent,
    StudioAgenteIndicadorComponent,
    StudioDecupagemComponent,
    StudioSequenciaComponent,
    StudioExportarComponent,
    StudioShortsComponent,
  ],
  providers: [StudioEdicaoStore],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-video.component.html',
  styleUrl: './studio-video.component.scss',
})
export class StudioVideoComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly studio = inject(StudioService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly edicao = inject(StudioEdicaoStore);

  readonly Tipo = StudioVideoTipo;
  readonly statusLista = STATUS_VIDEO;
  readonly proporcoes = PROPORCOES;

  readonly video = signal<StudioVideo | null>(null);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly salvoEm = signal<Date | null>(null);
  readonly aba = signal(0);
  /** O roteiro usou texto da IA (vai junto no salvar). */
  readonly roteiroGeradoPorIa = signal(false);
  readonly roteiroInstrucoes = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    titulo: ['', [Validators.required, Validators.maxLength(200)]],
    status: [StudioVideoStatus.Planejamento],
    dataGravacao: [null as Date | null],
    proporcao: [StudioProporcao.Horizontal16x9],
    normalizarVolume: [true],
    videoOrigemId: [null as string | null],
    roteiroHook: [''],
    roteiroDesenvolvimento: [''],
    roteiroCta: [''],
    roteiroFinalizacao: [''],
    roteiroNotas: [''],
  });

  private readonly valores = toSignal(this.form.valueChanges, { initialValue: this.form.getRawValue() });

  readonly ehShort = computed(() => this.video()?.tipo === StudioVideoTipo.Short);

  /** Texto atual dos blocos, para a IA (inclui o que ainda não foi salvo). */
  readonly roteiroAtual = computed(() => {
    const v = this.valores();
    return {
      roteiroHook: v.roteiroHook || null,
      roteiroDesenvolvimento: v.roteiroDesenvolvimento || null,
      roteiroCta: v.roteiroCta || null,
      roteiroFinalizacao: v.roteiroFinalizacao || null,
      roteiroNotas: v.roteiroNotas || null,
    };
  });

  readonly blocos = computed<BlocoRoteiro[]>(() => {
    const short = this.ehShort();
    return [
      {
        campo: 'roteiroHook',
        titulo: 'Hook',
        icone: 'bolt',
        dica: short
          ? 'Os primeiros 3 segundos: algo que faça parar de rolar a tela.'
          : 'Os primeiros 30 segundos: curiosidade ou contraste, nada de "olá pessoal".',
        linhas: 4,
      },
      {
        campo: 'roteiroDesenvolvimento',
        titulo: 'Desenvolvimento',
        icone: 'format_list_numbered',
        dica: 'Os tópicos na ordem em que você vai gravar: história, curiosidades, cenas.',
        linhas: short ? 5 : 12,
      },
      {
        campo: 'roteiroCta',
        titulo: 'CTA',
        icone: 'campaign',
        dica: 'Chamada natural e bem-humorada, dentro da história, nunca no começo.',
        linhas: 3,
      },
      {
        campo: 'roteiroFinalizacao',
        titulo: 'Finalização',
        icone: 'flag',
        dica: 'Fechamento que puxa para o próximo vídeo.',
        linhas: 3,
      },
    ];
  });

  /** Segundos estimados de fala por bloco. */
  readonly tempos = computed(() => {
    const v = this.valores();
    const r: Record<CampoRoteiro, number> = {
      roteiroHook: segundosDeFala(v.roteiroHook),
      roteiroDesenvolvimento: segundosDeFala(v.roteiroDesenvolvimento),
      roteiroCta: segundosDeFala(v.roteiroCta),
      roteiroFinalizacao: segundosDeFala(v.roteiroFinalizacao),
    };
    return r;
  });

  readonly tempoTotal = computed(() => Object.values(this.tempos()).reduce((s, n) => s + n, 0));

  /** Limite recomendado do hook em segundos (o short tem uma folga sobre os 3 s ideais). */
  readonly limiteHook = computed(() => (this.ehShort() ? 5 : 30));

  /** Hook passou do limite recomendado? */
  readonly hookLongo = computed(() => this.tempos().roteiroHook > this.limiteHook());

  ngOnInit(): void {
    this.route.paramMap.subscribe((p) => this.carregar(p.get('id')!));
  }

  carregar(id: string): void {
    this.carregando.set(true);
    this.erro.set(null);
    this.studio.obterVideo(id).subscribe({
      next: (video) => {
        this.aplicar(video);
        this.carregando.set(false);
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar o vídeo.'));
        this.carregando.set(false);
      },
    });
  }

  salvar(): void {
    const video = this.video();
    if (!video) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const v = this.form.getRawValue();
    const dto: StudioVideoAtualizar = {
      titulo: v.titulo.trim(),
      status: v.status,
      dataGravacao: paraDataIso(v.dataGravacao),
      proporcao: v.proporcao,
      normalizarVolume: v.normalizarVolume,
      videoOrigemId: video.tipo === StudioVideoTipo.Short ? v.videoOrigemId : null,
      roteiroHook: v.roteiroHook || null,
      roteiroDesenvolvimento: v.roteiroDesenvolvimento || null,
      roteiroCta: v.roteiroCta || null,
      roteiroFinalizacao: v.roteiroFinalizacao || null,
      roteiroNotas: v.roteiroNotas || null,
      roteiroGeradoPorIa: this.roteiroGeradoPorIa(),
      roteiroInstrucoes: this.roteiroInstrucoes(),
    };

    this.salvando.set(true);
    this.erro.set(null);
    this.studio.atualizarVideo(video.id, dto).subscribe({
      next: (salvo) => {
        this.aplicar(salvo);
        this.salvando.set(false);
        this.salvoEm.set(new Date());
      },
      error: (err) => {
        this.salvando.set(false);
        this.erro.set(mensagemDeErro(err, 'Não foi possível salvar o vídeo.'));
      },
    });
  }

  usarTextoIa(uso: UsoTextoIa): void {
    const controle = this.form.controls[uso.campo];
    const atual = controle.value.trim();
    controle.setValue(uso.acrescentar && atual ? `${atual}\n\n${uso.texto}` : uso.texto);
    controle.markAsDirty();
    this.roteiroGeradoPorIa.set(true);
  }

  excluir(): void {
    const video = this.video()!;
    if (!confirm(`Excluir o vídeo "${video.titulo}"?`)) return;
    this.studio.excluirVideo(video.id).subscribe({
      next: () => this.router.navigate(['/studio/ideias', video.ideiaId]),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível excluir o vídeo.')),
    });
  }

  tipo() {
    return rotulo(TIPOS_VIDEO, this.video()!.tipo);
  }

  status() {
    return rotulo(STATUS_VIDEO, this.video()!.status);
  }

  formatarTempo(segundos: number): string {
    if (segundos <= 0) return '0 s';
    if (segundos < 60) return `${segundos} s`;
    const m = Math.floor(segundos / 60);
    const s = segundos % 60;
    return s ? `${m} min ${s} s` : `${m} min`;
  }

  private aplicar(video: StudioVideo): void {
    const primeiro = this.video()?.id !== video.id;
    this.video.set(video);
    this.roteiroGeradoPorIa.set(video.roteiroGeradoPorIa);
    this.roteiroInstrucoes.set(video.roteiroInstrucoes);
    if (primeiro) {
      this.edicao.carregar(video).subscribe({
        error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível carregar os clipes do vídeo.')),
      });
    } else {
      this.edicao.video.set(video);
    }
    this.form.reset({
      titulo: video.titulo,
      status: video.status,
      dataGravacao: deDataIso(video.dataGravacao),
      proporcao: video.proporcao,
      normalizarVolume: video.normalizarVolume,
      videoOrigemId: video.videoOrigemId,
      roteiroHook: video.roteiroHook ?? '',
      roteiroDesenvolvimento: video.roteiroDesenvolvimento ?? '',
      roteiroCta: video.roteiroCta ?? '',
      roteiroFinalizacao: video.roteiroFinalizacao ?? '',
      roteiroNotas: video.roteiroNotas ?? '',
    });
  }
}

function segundosDeFala(texto: string | null | undefined): number {
  const palavras = (texto ?? '').trim().split(/\s+/).filter(Boolean).length;
  return Math.round((palavras / PALAVRAS_POR_MINUTO) * 60);
}
