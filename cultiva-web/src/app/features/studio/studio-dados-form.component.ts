import { ChangeDetectionStrategy, Component, OnInit, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { StudioProducaoCriar, StudioProducaoDados } from '../../core/models/studio.model';

/** aaaa-MM-dd para data local (new Date(texto) leria em UTC e voltaria um dia). */
const lerData = (iso: string | null): Date | null => {
  if (!iso) return null;
  const [ano, mes, dia] = iso.split('-').map(Number);
  return new Date(ano, mes - 1, dia);
};

const dataIso = (d: Date | null): string | null =>
  d && `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;

/** Dados do vídeo: usado para criar (com o campo da ideia) e para editar. */
@Component({
  selector: 'app-studio-dados-form',
  standalone: true,
  imports: [ReactiveFormsModule, MatButtonModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form class="cv-card dados" [formGroup]="form" (ngSubmit)="enviar()">
      <mat-form-field appearance="outline" subscriptSizing="dynamic" class="largo">
        <mat-label>Nome do vídeo</mat-label>
        <input matInput formControlName="titulo" maxlength="200" placeholder="Ex.: As praias de Santos" />
      </mat-form-field>
      @if (!inicial()) {
        <mat-form-field appearance="outline" subscriptSizing="dynamic" class="largo">
          <mat-label>Ideia</mat-label>
          <textarea matInput formControlName="ideia" rows="3" placeholder="O que você quer contar e por que alguém clicaria"></textarea>
        </mat-form-field>
      }
      <mat-form-field appearance="outline" subscriptSizing="dynamic">
        <mat-label>Local (opcional)</mat-label>
        <input matInput formControlName="local" maxlength="200" />
      </mat-form-field>
      <mat-form-field appearance="outline" subscriptSizing="dynamic">
        <mat-label>Data de gravação</mat-label>
        <input matInput [matDatepicker]="pickerGravacao" formControlName="dataGravacao" placeholder="dd/mm/aaaa" />
        <mat-datepicker-toggle matSuffix [for]="pickerGravacao" />
        <mat-datepicker #pickerGravacao />
        <mat-error>Use o formato dd/mm/aaaa.</mat-error>
      </mat-form-field>
      <mat-form-field appearance="outline" subscriptSizing="dynamic">
        <mat-label>Data de publicação</mat-label>
        <input matInput [matDatepicker]="pickerPublicacao" formControlName="dataPublicacao" placeholder="dd/mm/aaaa" />
        <mat-datepicker-toggle matSuffix [for]="pickerPublicacao" />
        <mat-datepicker #pickerPublicacao />
        <mat-error>Use o formato dd/mm/aaaa.</mat-error>
      </mat-form-field>
      <mat-form-field appearance="outline" subscriptSizing="dynamic">
        <mat-label>Prioridade</mat-label>
        <mat-select formControlName="prioridade">
          <mat-option [value]="5">Alta</mat-option>
          <mat-option [value]="3">Normal</mat-option>
          <mat-option [value]="1">Baixa</mat-option>
        </mat-select>
      </mat-form-field>
      <div class="largo acoes">
        <button mat-button type="button" (click)="cancelou.emit()">Cancelar</button>
        <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || salvando()">
          {{ salvando() ? 'Salvando...' : inicial() ? 'Salvar' : 'Criar vídeo' }}
        </button>
      </div>
    </form>
  `,
  styles: [`
    .dados {
      display: grid;
      grid-template-columns: repeat(4, minmax(0, 1fr));
      gap: var(--cv-space-3);
      padding: var(--cv-space-4) var(--cv-space-5);
      margin-bottom: var(--cv-space-4);
    }
    .largo { grid-column: 1 / -1; }
    .acoes { display: flex; justify-content: flex-end; gap: var(--cv-space-2); }
    @media (max-width: 1100px) { .dados { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @media (max-width: 640px) { .dados { grid-template-columns: minmax(0, 1fr); } }
  `],
})
export class StudioDadosFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);

  /** Vazio = vídeo novo. */
  readonly inicial = input<StudioProducaoDados | null>(null);
  readonly salvando = input(false);
  readonly salvou = output<StudioProducaoCriar>();
  readonly cancelou = output<void>();

  readonly form = this.fb.nonNullable.group({
    titulo: ['', [Validators.required, Validators.pattern(/\S/)]],
    ideia: [''],
    local: [''],
    dataGravacao: [null as Date | null],
    dataPublicacao: [null as Date | null],
    prioridade: [3],
  });

  ngOnInit(): void {
    const d = this.inicial();
    if (d)
      this.form.patchValue({
        titulo: d.titulo,
        local: d.local ?? '',
        dataGravacao: lerData(d.dataGravacao),
        dataPublicacao: lerData(d.dataPublicacao),
        prioridade: d.prioridade,
      });
  }

  enviar(): void {
    if (this.form.invalid) return;
    const v = this.form.getRawValue();
    this.salvou.emit({
      titulo: v.titulo.trim(),
      ideia: v.ideia.trim() || null,
      local: v.local.trim() || null,
      dataGravacao: dataIso(v.dataGravacao),
      dataPublicacao: dataIso(v.dataPublicacao),
      prioridade: v.prioridade,
    });
  }
}
