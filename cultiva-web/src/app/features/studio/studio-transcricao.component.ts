import { ChangeDetectionStrategy, Component, OnDestroy, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { StudioService } from '../../core/services/studio.service';
import { ArquivoLocal, PastaLocal, StudioAgenteService } from '../../core/services/studio-agente.service';
import {
  StudioTarefaStatus,
  StudioTranscricao,
  baixarTexto,
  formatarTempo,
  gerarSrt,
  transcrevendo,
  utc,
} from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI } from '../../shared/ui/cv-ui';

/** Escolhe o áudio no PC, pede a transcrição ao agente e mostra o resultado. */
@Component({
  selector: 'app-studio-transcricao',
  standalone: true,
  imports: [DatePipe, FormsModule, MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-transcricao.component.html',
  styles: [`
    :host { display: flex; flex-direction: column; gap: var(--cv-space-3); }
    p { margin: 0; }
    .sub { font-size: 12px; color: var(--cv-text-muted); overflow-wrap: anywhere; }
    .pedido { display: flex; flex-wrap: wrap; align-items: flex-start; gap: var(--cv-space-2); }
    .pedido mat-form-field { flex: 1 1 320px; }
    .pedido button { margin-top: 8px; }
    .andamento, .resultado { display: flex; flex-direction: column; gap: var(--cv-space-2); }
    .andamento button { align-self: flex-start; }
    .acoes { display: flex; flex-wrap: wrap; gap: var(--cv-space-2); }
    .navegador { border: 1px solid var(--cv-border); border-radius: var(--cv-radius-md); padding: var(--cv-space-2); }
    .navegador__topo { display: flex; align-items: center; gap: var(--cv-space-2); }
    .navegador__topo span { flex: 1; min-width: 0; font-size: 13px; overflow-wrap: anywhere; }
    ul, ol { margin: 0; padding: 0; list-style: none; max-height: 320px; overflow-y: auto; }
    ul button {
      display: flex; align-items: center; gap: var(--cv-space-2); width: 100%; padding: 6px 8px;
      border: 0; border-radius: var(--cv-radius-sm); background: none; color: inherit; font: inherit; text-align: left; cursor: pointer;
    }
    ul button:hover { background: var(--cv-surface-muted); }
    ul mat-icon { color: var(--cv-text-muted); flex: none; }
    ul .arquivo mat-icon { color: var(--cv-primary); }
    ul .sub { margin-left: auto; white-space: nowrap; }
    ol { border: 1px solid var(--cv-border); border-radius: var(--cv-radius-md); padding: var(--cv-space-3); }
    ol li { display: flex; gap: var(--cv-space-3); padding: 2px 0; }
    time { flex: none; min-width: 48px; color: var(--cv-text-muted); font-variant-numeric: tabular-nums; }
  `],
})
export class StudioTranscricaoComponent implements OnInit, OnDestroy {
  private readonly studio = inject(StudioService);
  private readonly agente = inject(StudioAgenteService);

  readonly producaoId = input.required<string>();
  readonly titulo = input.required<string>();
  readonly transcricao = input.required<StudioTranscricao | null>();
  readonly mudou = output<StudioTranscricao>();

  readonly StatusTarefa = StudioTarefaStatus;
  readonly formatarTempo = formatarTempo;
  readonly utc = utc;

  readonly caminho = signal('');
  readonly pedindo = signal(false);
  readonly copiado = signal(false);
  readonly erro = signal<string | null>(null);
  readonly tarefa = computed(() => this.transcricao()?.tarefa ?? null);
  readonly ativa = computed(() => transcrevendo(this.transcricao()));
  readonly agenteOk = computed(() => {
    const s = this.agente.saude();
    return !!s && s.conectado;
  });

  // Navegador de pastas (pelo agente deste PC)
  readonly navegando = signal(false);
  readonly pasta = signal<string | null>(null);
  readonly pastas = signal<PastaLocal[]>([]);
  readonly arquivos = signal<ArquivoLocal[]>([]);
  readonly erroPasta = signal<string | null>(null);

  private timer: ReturnType<typeof setTimeout> | null = null;
  private destruido = false;

  ngOnInit(): void {
    this.agente.acompanhar();
    this.caminho.set(this.transcricao()?.caminho ?? '');
    this.agendar(this.transcricao());
  }

  ngOnDestroy(): void {
    this.destruido = true;
    this.agente.parar();
    if (this.timer) clearTimeout(this.timer);
  }

  transcrever(): void {
    this.pedindo.set(true);
    this.erro.set(null);
    this.studio.pedirTranscricao(this.producaoId(), this.caminho().trim()).subscribe({
      next: (t) => {
        this.pedindo.set(false);
        this.navegando.set(false);
        this.receber(t);
      },
      error: (err) => {
        this.pedindo.set(false);
        this.erro.set(mensagemDeErro(err, 'Não foi possível pedir a transcrição.'));
      },
    });
  }

  cancelar(): void {
    this.studio.cancelarTranscricao(this.producaoId()).subscribe({
      next: () => this.atualizar(),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível cancelar.')),
    });
  }

  baixarSrt(): void {
    baixarTexto(`${this.titulo()}.srt`, gerarSrt(this.transcricao()?.segmentos ?? []));
  }

  async copiar(): Promise<void> {
    const texto = (this.transcricao()?.segmentos ?? []).map((s) => s.t).join(' ');
    try {
      await navigator.clipboard.writeText(texto);
      this.copiado.set(true);
      setTimeout(() => this.copiado.set(false), 2500);
    } catch {
      this.erro.set('O navegador não deixou copiar.');
    }
  }

  // ── Andamento ───────────────────────────────────────────────────────────

  private atualizar(): void {
    this.studio.obterTranscricao(this.producaoId()).subscribe({
      next: (t) => t && this.receber(t),
      error: () => this.agendar(this.transcricao()),
    });
  }

  private receber(t: StudioTranscricao): void {
    if (this.destruido) return;
    this.mudou.emit(t);
    this.agendar(t);
  }

  /** Enquanto o agente trabalha, atualiza a cada 3 s. */
  private agendar(t: StudioTranscricao | null): void {
    if (this.timer) clearTimeout(this.timer);
    if (!this.destruido && transcrevendo(t)) this.timer = setTimeout(() => this.atualizar(), 3000);
  }

  // ── Navegador de pastas ─────────────────────────────────────────────────

  navegar(): void {
    this.navegando.set(true);
    this.irPara(null);
  }

  irPara(caminho: string | null): void {
    this.erroPasta.set(null);
    this.agente.listarPastas(caminho).subscribe({
      next: (r) => {
        this.pasta.set(caminho);
        this.pastas.set(r.pastas);
        this.arquivos.set(r.arquivos);
      },
      error: () =>
        this.erroPasta.set(caminho ? 'Não foi possível abrir esta pasta.' : 'O agente do Studio não respondeu neste PC. Digite o caminho.'),
    });
  }

  subir(): void {
    const partes = (this.pasta() ?? '').replace(/\\+$/, '').split('\\');
    partes.pop();
    this.irPara(partes.length === 0 ? null : partes.length === 1 ? `${partes[0]}\\` : partes.join('\\'));
  }

  usar(caminho: string): void {
    this.caminho.set(caminho);
    this.navegando.set(false);
  }
}
