import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { StudioService } from '../../core/services/studio.service';
import {
  FORMATOS,
  STATUS_IDEIA,
  StudioFormato,
  StudioIdeiaRequest,
  StudioIdeiaStatus,
} from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';

@Component({
  selector: 'app-studio-ideia-form',
  standalone: true,
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-ideia-form.component.html',
  styles: [`
    :host { display: block; }
    .estreito { max-width: 820px; }
    .estrelas { display: flex; gap: 2px; align-items: center; }
    .estrelas button { border: 0; background: none; cursor: pointer; padding: 2px; font-size: 22px; line-height: 1; color: var(--cv-border); }
    .estrelas button.ativa { color: var(--cv-warning); }
    .estrelas span { margin-left: var(--cv-space-2); font-size: 13px; color: var(--cv-text-muted); }
    .rotulo { display: block; font-size: 12px; color: var(--cv-text-muted); margin-bottom: 4px; }
  `],
})
export class StudioIdeiaFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly studio = inject(StudioService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly formatos = FORMATOS;
  readonly statusLista = STATUS_IDEIA;
  readonly niveis = [1, 2, 3, 4, 5];

  readonly form = this.fb.nonNullable.group({
    titulo: ['', [Validators.required, Validators.maxLength(200)]],
    local: ['', Validators.maxLength(200)],
    descricao: [''],
    formato: [StudioFormato.LongoEShorts],
    status: [StudioIdeiaStatus.Ideia],
    prioridade: [3],
    tags: ['', Validators.maxLength(500)],
    notas: [''],
  });

  ideiaId: string | null = null;
  readonly salvando = signal(false);
  readonly mensagemErro = signal<string | null>(null);

  ngOnInit(): void {
    this.ideiaId = this.route.snapshot.paramMap.get('id');
    if (!this.ideiaId) return;

    this.studio.obterIdeia(this.ideiaId).subscribe({
      next: (ideia) =>
        this.form.patchValue({
          titulo: ideia.titulo,
          local: ideia.local ?? '',
          descricao: ideia.descricao ?? '',
          formato: ideia.formato,
          status: ideia.status,
          prioridade: ideia.prioridade,
          tags: ideia.tags ?? '',
          notas: ideia.notas ?? '',
        }),
      error: (err) => this.mensagemErro.set(mensagemDeErro(err, 'Não foi possível carregar a ideia.')),
    });
  }

  definirPrioridade(nivel: number): void {
    this.form.controls.prioridade.setValue(nivel);
  }

  salvar(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const v = this.form.getRawValue();
    const dto: StudioIdeiaRequest = {
      titulo: v.titulo.trim(),
      local: v.local.trim() || null,
      descricao: v.descricao.trim() || null,
      formato: v.formato,
      status: v.status,
      prioridade: v.prioridade,
      tags: v.tags.trim() || null,
      notas: v.notas.trim() || null,
    };

    this.salvando.set(true);
    this.mensagemErro.set(null);
    const acao = this.ideiaId ? this.studio.atualizarIdeia(this.ideiaId, dto) : this.studio.criarIdeia(dto);
    acao.subscribe({
      next: (salva) => this.router.navigate(['/studio/ideias', salva.id]),
      error: (err) => {
        this.salvando.set(false);
        this.mensagemErro.set(mensagemDeErro(err, 'Não foi possível salvar a ideia.'));
      },
    });
  }

  cancelar(): void {
    if (this.ideiaId) this.router.navigate(['/studio/ideias', this.ideiaId]);
    else this.router.navigate(['/studio']);
  }
}
