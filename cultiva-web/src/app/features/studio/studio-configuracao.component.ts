import { ChangeDetectionStrategy, Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { StudioService } from '../../core/services/studio.service';
import { StudioAgenteService } from '../../core/services/studio-agente.service';
import { StudioConfiguracao, utc } from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI } from '../../shared/ui/cv-ui';

@Component({
  selector: 'app-studio-configuracao',
  standalone: true,
  imports: [DatePipe, RouterLink, ReactiveFormsModule, MatButtonModule, MatIconModule, MatFormFieldModule, MatInputModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-configuracao.component.html',
  styleUrl: './studio-configuracao.component.scss',
})
export class StudioConfiguracaoComponent implements OnInit, OnDestroy {
  private readonly fb = inject(FormBuilder);
  private readonly studio = inject(StudioService);
  readonly agente = inject(StudioAgenteService);

  readonly utc = utc;
  readonly config = signal<StudioConfiguracao | null>(null);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly gerandoToken = signal(false);
  readonly erro = signal<string | null>(null);
  readonly salvo = signal(false);
  readonly token = signal<string | null>(null);
  readonly copiado = signal(false);

  readonly form = this.fb.nonNullable.group({
    instrucoesCanal: [''],
    limiarSilencio: [0.6, [Validators.required, Validators.min(0.2), Validators.max(5)]],
    respiro: [0.15, [Validators.required, Validators.min(0), Validators.max(1)]],
  });

  /** Situação do agente vista por dois lados: o site (último sinal na API) e este navegador (localhost). */
  readonly local = computed(() => this.agente.saude());

  private timer: ReturnType<typeof setInterval> | null = null;

  ngOnInit(): void {
    this.agente.acompanhar();
    this.studio.obterConfiguracao().subscribe({
      next: (c) => {
        this.aplicar(c);
        this.carregando.set(false);
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar a configuração.'));
        this.carregando.set(false);
      },
    });
    // Status do agente na API (o sinal chega a cada ~20 s)
    this.timer = setInterval(() => this.atualizarStatus(), 10_000);
  }

  ngOnDestroy(): void {
    this.agente.parar();
    if (this.timer) clearInterval(this.timer);
  }

  salvar(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    this.salvando.set(true);
    this.erro.set(null);
    this.studio
      .salvarConfiguracao({ instrucoesCanal: v.instrucoesCanal.trim() || null, limiarSilencio: v.limiarSilencio, respiro: v.respiro })
      .subscribe({
        next: (c) => {
          this.aplicar(c);
          this.salvando.set(false);
          this.salvo.set(true);
        },
        error: (err) => {
          this.salvando.set(false);
          this.erro.set(mensagemDeErro(err, 'Não foi possível salvar.'));
        },
      });
  }

  usarPadrao(): void {
    this.form.controls.instrucoesCanal.setValue(this.config()?.instrucoesPadrao ?? '');
    this.form.markAsDirty();
  }

  gerarToken(): void {
    const c = this.config();
    if (c?.agenteTemToken && !confirm('Gerar um token novo desliga o agente que usa o token atual até você colar o novo nele. Continuar?'))
      return;
    this.gerandoToken.set(true);
    this.studio.gerarToken().subscribe({
      next: (r) => {
        this.token.set(r.token);
        this.copiado.set(false);
        this.gerandoToken.set(false);
        this.config.update((x) => (x ? { ...x, agenteTemToken: true, agenteTokenGeradoEm: new Date().toISOString() } : x));
      },
      error: (err) => {
        this.gerandoToken.set(false);
        this.erro.set(mensagemDeErro(err, 'Não foi possível gerar o token.'));
      },
    });
  }

  async copiarToken(): Promise<void> {
    const t = this.token();
    if (!t) return;
    try {
      await navigator.clipboard.writeText(t);
      this.copiado.set(true);
    } catch {
      this.copiado.set(false);
    }
  }

  private atualizarStatus(): void {
    this.studio.statusAgente().subscribe({
      next: (s) => this.config.update((c) => (c ? { ...c, agente: s } : c)),
      error: () => undefined,
    });
  }

  private aplicar(c: StudioConfiguracao): void {
    this.config.set(c);
    this.form.reset({
      instrucoesCanal: c.instrucoesCanal ?? '',
      limiarSilencio: c.limiarSilencio,
      respiro: c.respiro,
    });
  }
}
