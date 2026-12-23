import { ChangeDetectionStrategy, Component, HostListener, OnInit, inject, signal } from '@angular/core';
import { CdkDragDrop, DragDropModule, moveItemInArray } from '@angular/cdk/drag-drop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { StudioService } from '../../core/services/studio.service';
import { FASES, StudioEtapaModelo, StudioEtapaTipo, StudioFase } from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI } from '../../shared/ui/cv-ui';

/** Modelo do workflow: quais etapas entram nos vídeos novos e em que ordem. */
@Component({
  selector: 'app-studio-workflow',
  standalone: true,
  imports: [DragDropModule, FormsModule, RouterLink, MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule, MatSelectModule, MatSlideToggleModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-workflow.component.html',
  styleUrl: './studio-workflow.component.scss',
})
export class StudioWorkflowComponent implements OnInit {
  private readonly studio = inject(StudioService);

  readonly Tipo = StudioEtapaTipo;
  readonly fases = FASES;

  readonly modelos = signal<StudioEtapaModelo[]>([]);
  readonly aberta = signal<StudioEtapaModelo | null>(null);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly mudou = signal(false);
  readonly erro = signal<string | null>(null);

  ngOnInit(): void {
    this.studio.listarModelos().subscribe({
      next: (l) => {
        this.modelos.set(l);
        this.carregando.set(false);
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar as etapas.'));
        this.carregando.set(false);
      },
    });
  }

  @HostListener('window:beforeunload', ['$event'])
  aoFechar(evento: BeforeUnloadEvent): void {
    if (this.mudou()) evento.preventDefault();
  }

  marcar(): void {
    this.mudou.set(true);
  }

  abrir(m: StudioEtapaModelo): void {
    this.aberta.set(this.aberta() === m ? null : m);
  }

  soltar(evento: CdkDragDrop<unknown>): void {
    if (evento.previousIndex === evento.currentIndex) return;
    const lista = [...this.modelos()];
    moveItemInArray(lista, evento.previousIndex, evento.currentIndex);
    this.modelos.set(lista);
    this.marcar();
  }

  adicionar(): void {
    const nova: StudioEtapaModelo = {
      id: null, tipo: StudioEtapaTipo.Personalizada, fase: StudioFase.PosPublicacao, nome: '', dica: null, instrucoes: null,
      checklist: null, ferramentaNome: null, ferramentaUrl: null, ligada: true,
    };
    this.modelos.update((l) => [...l, nova]);
    this.aberta.set(nova);
    this.marcar();
  }

  remover(m: StudioEtapaModelo): void {
    if (!confirm(`Excluir a etapa "${m.nome}" do modelo? Vídeos já criados continuam com ela.`)) return;
    this.modelos.update((l) => l.filter((x) => x !== m));
    this.marcar();
  }

  salvar(): void {
    if (this.modelos().some((m) => !m.nome.trim())) {
      this.erro.set('Dê um nome a todas as etapas.');
      return;
    }
    const abertaEm = this.modelos().indexOf(this.aberta()!);
    this.salvando.set(true);
    this.erro.set(null);
    this.studio.salvarModelos(this.modelos()).subscribe({
      next: (l) => {
        this.modelos.set(l);
        this.aberta.set(l[abertaEm] ?? null);
        this.salvando.set(false);
        this.mudou.set(false);
      },
      error: (err) => {
        this.salvando.set(false);
        this.erro.set(mensagemDeErro(err, 'Não foi possível salvar as etapas.'));
      },
    });
  }

  nomeFase(fase: StudioFase): string {
    return FASES.find((f) => f.valor === fase)?.texto ?? '';
  }
}
