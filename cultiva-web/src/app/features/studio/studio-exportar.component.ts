import { ChangeDetectionStrategy, Component, OnDestroy, OnInit, computed, inject, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { StudioService } from '../../core/services/studio.service';
import { StudioAgenteService } from '../../core/services/studio-agente.service';
import {
  PAPEIS,
  STATUS_TAREFA,
  StudioTarefa,
  StudioTarefaStatus,
  StudioTarefaTipo,
  duracaoMantida,
  formatarDuracao,
  rotulo,
  tarefaAtiva,
  utc,
} from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI } from '../../shared/ui/cv-ui';
import { StudioEdicaoStore } from './studio-edicao.store';

interface ResultadoExportacao {
  mensagem?: string;
  pasta?: string;
  arquivos?: string[];
}

@Component({
  selector: 'app-studio-exportar',
  standalone: true,
  imports: [DatePipe, FormsModule, MatButtonModule, MatIconModule, MatSlideToggleModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-exportar.component.html',
  styleUrl: './studio-exportar.component.scss',
})
export class StudioExportarComponent implements OnInit, OnDestroy {
  private readonly studio = inject(StudioService);
  readonly edicao = inject(StudioEdicaoStore);
  readonly agente = inject(StudioAgenteService);

  readonly normalizarVolume = input(true);

  readonly utc = utc;
  readonly formatarDuracao = formatarDuracao;
  readonly duracaoMantida = duracaoMantida;
  readonly Status = StudioTarefaStatus;

  readonly tarefas = signal<StudioTarefa[]>([]);
  readonly erro = signal<string | null>(null);
  readonly enviando = signal(false);

  normalizar = true;
  gerarSrt = true;

  readonly exportacoes = computed(() => this.tarefas().filter((t) => t.tipo === StudioTarefaTipo.Exportar));
  readonly atual = computed(() => this.exportacoes().find((t) => tarefaAtiva(t)) ?? null);
  readonly ultima = computed(() => this.exportacoes().find((t) => !tarefaAtiva(t)) ?? null);

  private timer: ReturnType<typeof setTimeout> | null = null;

  ngOnInit(): void {
    this.normalizar = this.normalizarVolume();
    this.agente.acompanhar();
    this.carregar();
  }

  ngOnDestroy(): void {
    this.agente.parar();
    if (this.timer) clearTimeout(this.timer);
  }

  carregar(): void {
    const v = this.edicao.video();
    if (!v) return;
    this.studio.listarTarefas(v.id).subscribe({
      next: (t) => {
        this.tarefas.set(t);
        if (this.timer) clearTimeout(this.timer);
        if (this.atual()) this.timer = setTimeout(() => this.carregar(), 2000);
      },
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível carregar as exportações.')),
    });
  }

  exportar(): void {
    const v = this.edicao.video()!;
    if (this.edicao.alterada()) {
      // Exporta o que está salvo: salva antes
      this.edicao.salvar().subscribe({
        next: () => this.enviar(v.id),
        error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível salvar a sequência antes de exportar.')),
      });
    } else {
      this.enviar(v.id);
    }
  }

  private enviar(videoId: string): void {
    this.enviando.set(true);
    this.erro.set(null);
    this.studio.exportar(videoId, { normalizarVolume: this.normalizar, gerarSrt: this.gerarSrt }).subscribe({
      next: () => {
        this.enviando.set(false);
        this.carregar();
      },
      error: (err) => {
        this.enviando.set(false);
        this.erro.set(mensagemDeErro(err, 'Não foi possível pedir a exportação.'));
      },
    });
  }

  cancelar(t: StudioTarefa): void {
    this.studio.cancelarTarefa(t.id).subscribe({
      next: () => this.carregar(),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível cancelar.')),
    });
  }

  resultado(t: StudioTarefa): ResultadoExportacao | null {
    if (!t.resultadoJson) return null;
    try {
      return JSON.parse(t.resultadoJson) as ResultadoExportacao;
    } catch {
      return null;
    }
  }

  abrirPasta(pasta: string): void {
    this.agente.abrirPasta(pasta).subscribe({
      error: () => this.erro.set('O agente deste PC não conseguiu abrir a pasta.'),
    });
  }

  statusTarefa(t: StudioTarefa) {
    return rotulo(STATUS_TAREFA, t.status);
  }

  papel(p: number) {
    return rotulo(PAPEIS, p);
  }
}
