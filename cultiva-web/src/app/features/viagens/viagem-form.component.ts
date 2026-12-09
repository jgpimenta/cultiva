import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { ViagemService } from '../../core/services/viagem.service';
import { ViagemRequest, deDataIso, mensagemDeErro, paraDataIso } from '../../core/models/viagem.model';

/** O fim não pode ser antes do início. */
function periodoValido(grupo: AbstractControl): ValidationErrors | null {
  const ini = grupo.get('dataInicio')?.value as Date | null;
  const fim = grupo.get('dataFim')?.value as Date | null;
  return ini && fim && fim < ini ? { periodo: true } : null;
}

@Component({
  selector: 'app-viagem-form',
  standalone: true,
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatDatepickerModule, MatButtonModule, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './viagem-form.component.html',
  styles: [':host { display: block; } .estreito { max-width: 760px; }'],
})
export class ViagemFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly viagemService = inject(ViagemService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly form = this.fb.group(
    {
      nome: ['', [Validators.required, Validators.maxLength(150)]],
      dataInicio: [null as Date | null],
      dataFim: [null as Date | null],
    },
    { validators: periodoValido },
  );

  viagemId: string | null = null;
  readonly salvando = signal(false);
  readonly mensagemErro = signal<string | null>(null);

  ngOnInit(): void {
    this.viagemId = this.route.snapshot.paramMap.get('id');
    if (!this.viagemId) return;

    this.viagemService.obterPorId(this.viagemId).subscribe({
      next: (v) =>
        this.form.patchValue({ nome: v.nome, dataInicio: deDataIso(v.dataInicio), dataFim: deDataIso(v.dataFim) }),
      error: (err) => this.mensagemErro.set(mensagemDeErro(err, 'Não foi possível carregar a viagem.')),
    });
  }

  salvar(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      const c = this.form.controls;
      this.mensagemErro.set(
        c.nome.invalid
          ? 'Informe o nome da viagem.'
          : c.dataInicio.invalid || c.dataFim.invalid
            ? 'Data inválida. Use o formato dd/mm/aaaa.'
            : 'A data de fim não pode ser anterior à data de início.',
      );
      return;
    }

    const v = this.form.getRawValue();
    const dto: ViagemRequest = {
      nome: (v.nome ?? '').trim(),
      dataInicio: paraDataIso(v.dataInicio),
      dataFim: paraDataIso(v.dataFim),
    };

    this.salvando.set(true);
    this.mensagemErro.set(null);

    const acao = this.viagemId ? this.viagemService.atualizar(this.viagemId, dto) : this.viagemService.criar(dto);
    acao.subscribe({
      next: (salva) => this.router.navigate(['/viagens', salva.id]),
      error: (err) => {
        this.salvando.set(false);
        this.mensagemErro.set(mensagemDeErro(err, 'Não foi possível salvar a viagem.'));
      },
    });
  }

  cancelar(): void {
    this.router.navigate(this.viagemId ? ['/viagens', this.viagemId] : ['/viagens']);
  }
}
