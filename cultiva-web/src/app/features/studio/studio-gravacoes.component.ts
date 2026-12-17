import { ChangeDetectionStrategy, Component, OnDestroy, OnInit, computed, inject, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { StudioService } from '../../core/services/studio.service';
import { PastaLocal, StudioAgenteService } from '../../core/services/studio-agente.service';
import {
  STATUS_GRAVACAO,
  StudioGravacao,
  StudioGravacaoStatus,
  StudioTarefa,
  formatarDuracao,
  rotulo,
  tarefaAtiva,
  utc,
} from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI } from '../../shared/ui/cv-ui';

/** Pastas de gravação da ideia: importar, acompanhar o agente, reprocessar e limpar. */
@Component({
  selector: 'app-studio-gravacoes',
  standalone: true,
  imports: [DatePipe, FormsModule, MatButtonModule, MatIconModule, MatFormFieldModule, MatInputModule, MatMenuModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-gravacoes.component.html',
  styleUrl: './studio-gravacoes.component.scss',
})
export class StudioGravacoesComponent implements OnInit, OnDestroy {
  private readonly studio = inject(StudioService);
  readonly agente = inject(StudioAgenteService);

  readonly ideiaId = input.required<string>();

  readonly utc = utc;
  readonly formatarDuracao = formatarDuracao;
  readonly Status = StudioGravacaoStatus;

  readonly gravacoes = signal<StudioGravacao[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly aviso = signal<string | null>(null);
  readonly importando = signal(false);
  readonly limpeza = signal<StudioTarefa | null>(null);

  caminho = '';

  // Navegador de pastas (via agente local)
  readonly navegando = signal(false);
  readonly pastaAtual = signal<string | null>(null);
  readonly pastas = signal<PastaLocal[]>([]);
  readonly videosNaPasta = signal(0);
  readonly erroPastas = signal<string | null>(null);

  readonly algumaAtiva = computed(() => this.gravacoes().some((g) => tarefaAtiva(g.tarefaAtiva)) || tarefaAtiva(this.limpeza()));
  readonly totalClipes = computed(() => this.gravacoes().reduce((s, g) => s + g.totalClipes, 0));
  readonly agenteOk = computed(() => {
    const s = this.agente.saude();
    return !!s && s.conectado;
  });

  private timer: ReturnType<typeof setTimeout> | null = null;

  ngOnInit(): void {
    this.agente.acompanhar();
    this.carregar();
  }

  ngOnDestroy(): void {
    this.agente.parar();
    if (this.timer) clearTimeout(this.timer);
  }

  carregar(): void {
    this.studio.listarGravacoes(this.ideiaId()).subscribe({
      next: (g) => {
        this.gravacoes.set(g);
        this.carregando.set(false);
        this.agendar();
      },
      error: (err) => {
        this.carregando.set(false);
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar as gravações.'));
      },
    });
  }

  /** Enquanto o agente trabalha, atualiza a cada 3 s. */
  private agendar(): void {
    if (this.timer) clearTimeout(this.timer);
    if (!this.algumaAtiva()) return;
    this.timer = setTimeout(() => {
      const limpeza = this.limpeza();
      if (limpeza && tarefaAtiva(limpeza)) {
        this.studio.listarTarefas(this.ideiaId()).subscribe((t) => {
          const atual = t.find((x) => x.id === limpeza.id);
          if (atual) this.limpeza.set(atual);
        });
      }
      this.carregar();
    }, 3000);
  }

  importar(): void {
    const caminho = this.caminho.trim();
    if (!caminho) return;
    this.importando.set(true);
    this.erro.set(null);
    this.studio.importarGravacao(this.ideiaId(), caminho).subscribe({
      next: () => {
        this.caminho = '';
        this.navegando.set(false);
        this.importando.set(false);
        this.carregar();
      },
      error: (err) => {
        this.importando.set(false);
        this.erro.set(mensagemDeErro(err, 'Não foi possível importar a pasta.'));
      },
    });
  }

  reprocessar(g: StudioGravacao, retranscrever: boolean): void {
    this.studio.reprocessarGravacao(g.id, retranscrever).subscribe({
      next: () => this.carregar(),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível reprocessar.')),
    });
  }

  cancelar(g: StudioGravacao): void {
    if (!g.tarefaAtiva) return;
    this.studio.cancelarTarefa(g.tarefaAtiva.id).subscribe({
      next: () => this.carregar(),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível cancelar.')),
    });
  }

  excluir(g: StudioGravacao): void {
    if (!confirm(`Remover a gravação "${g.caminhoPasta}" do Studio?\n\nOs vídeos originais no seu PC não são apagados.`)) return;
    this.studio.excluirGravacao(g.id).subscribe({
      next: () => this.carregar(),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível remover a gravação.')),
    });
  }

  limpar(): void {
    if (!confirm('Apagar as versões leves (proxies) e exportações desta ideia no seu PC?\n\nOs vídeos originais ficam intactos. Para editar de novo será preciso reprocessar.'))
      return;
    this.studio.limparArquivos(this.ideiaId()).subscribe({
      next: (t) => {
        this.limpeza.set(t);
        this.aviso.set('Limpeza enviada ao agente.');
        this.agendar();
      },
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível pedir a limpeza.')),
    });
  }

  abrirPasta(g: StudioGravacao): void {
    this.agente.abrirPasta(g.caminhoPasta).subscribe({
      error: () => this.erro.set('O agente deste PC não conseguiu abrir a pasta.'),
    });
  }

  status(g: StudioGravacao) {
    return rotulo(STATUS_GRAVACAO, g.status);
  }

  ativa(g: StudioGravacao): boolean {
    return tarefaAtiva(g.tarefaAtiva);
  }

  // ── Navegador de pastas ─────────────────────────────────────────────────

  abrirNavegador(): void {
    this.navegando.set(true);
    const inicial = this.caminho.trim() || null;
    this.irPara(inicial);
  }

  irPara(caminho: string | null): void {
    this.erroPastas.set(null);
    this.agente.listarPastas(caminho).subscribe({
      next: (r) => {
        this.pastaAtual.set(caminho);
        this.pastas.set(r.pastas);
        this.videosNaPasta.set(r.videos);
      },
      error: () =>
        this.erroPastas.set(caminho ? 'Não foi possível abrir esta pasta.' : 'O agente do Studio não respondeu neste PC.'),
    });
  }

  subir(): void {
    const atual = this.pastaAtual();
    if (!atual) return;
    const semBarra = atual.replace(/[\\/]+$/, '');
    const k = semBarra.lastIndexOf('\\');
    this.irPara(k > 2 ? semBarra.slice(0, k) : k === 2 ? semBarra.slice(0, 3) : null);
  }

  escolherAtual(): void {
    const atual = this.pastaAtual();
    if (!atual) return;
    this.caminho = atual;
    this.navegando.set(false);
  }
}
