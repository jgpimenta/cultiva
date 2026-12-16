// features/empresas/empresa-form.component.ts
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Observable, of, switchMap } from 'rxjs';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { EmpresaService } from '../../core/services/empresa.service';
import {
  Empresa,
  EmpresaRequest,
  NOMES_TIPO_EMPRESA,
  TipoEmpresa,
  cnpjValido,
  formatarCnpj,
} from '../../core/models/empresa.model';

function validarCnpj(control: AbstractControl): ValidationErrors | null {
  return !control.value || cnpjValido(control.value) ? null : { cnpj: true };
}

@Component({
  selector: 'app-empresa-form',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDatepickerModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './empresa-form.component.html',
  styleUrl: './empresa-form.component.scss',
})
export class EmpresaFormComponent {
  private readonly fb = inject(FormBuilder);
  private readonly service = inject(EmpresaService);
  private readonly router = inject(Router);

  readonly empresaId = inject(ActivatedRoute).snapshot.paramMap.get('id');
  readonly modoEdicao = !!this.empresaId;

  readonly tipos = Object.values(TipoEmpresa).filter((v): v is TipoEmpresa => typeof v === 'number');
  readonly nomesTipo = NOMES_TIPO_EMPRESA;

  readonly carregando = signal(this.modoEdicao);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly empresa = signal<Empresa | null>(null);

  readonly form = this.fb.group({
    razaoSocial: ['', [Validators.required, Validators.maxLength(200)]],
    nomeFantasia: ['', [Validators.required, Validators.maxLength(200)]],
    cnpj: ['', [Validators.required, validarCnpj]],
    tipoEmpresa: [null as TipoEmpresa | null, Validators.required],
    inscricaoEstadual: ['', Validators.maxLength(30)],
    dtConstituicao: [null as Date | null],
    email: ['', [Validators.email, Validators.maxLength(150)]],
    telefoneComercial: ['', Validators.maxLength(20)],
    whatsapp: ['', Validators.maxLength(20)],
    site: ['', Validators.maxLength(200)],
    instagram: ['', Validators.maxLength(100)],
    facebook: ['', Validators.maxLength(100)],
    linkedin: ['', Validators.maxLength(100)],
    tikTok: ['', Validators.maxLength(100)],
    observacao: [''],
  });

  constructor() {
    if (this.empresaId) {
      this.service.obterPorId(this.empresaId).subscribe({
        next: (empresa) => {
          this.empresa.set(empresa);
          this.form.patchValue({
            ...empresa,
            cnpj: formatarCnpj(empresa.cnpj),
            dtConstituicao: empresa.dtConstituicao ? new Date(empresa.dtConstituicao) : null,
          });
          this.carregando.set(false);
        },
        error: (e) => {
          this.erro.set(this.mensagem(e, 'Não foi possível carregar a empresa.'));
          this.carregando.set(false);
        },
      });
    }
  }

  /** Aplica a máscara 00.000.000/0000-00 enquanto digita. */
  mascararCnpj(): void {
    const controle = this.form.controls.cnpj;
    const v = (controle.value ?? '').replace(/[^0-9A-Za-z]/g, '').toUpperCase().slice(0, 14);
    let saida = v.slice(0, 2);
    if (v.length > 2) saida += '.' + v.slice(2, 5);
    if (v.length > 5) saida += '.' + v.slice(5, 8);
    if (v.length > 8) saida += '/' + v.slice(8, 12);
    if (v.length > 12) saida += '-' + v.slice(12);
    if (saida !== controle.value) {
      controle.setValue(saida, { emitEvent: false });
    }
  }

  salvar(): void {
    this.erro.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.erro.set('Preencha corretamente os campos obrigatórios.');
      return;
    }

    const dados = this.montarRequisicao();
    this.salvando.set(true);

    let acao: Observable<unknown>;
    if (this.empresaId) {
      const id = this.empresaId;
      const { cnpj, ...semCnpj } = dados;
      const cnpjMudou = cnpj !== (this.empresa()?.cnpj ?? '');
      acao = this.service
        .atualizar(id, semCnpj)
        .pipe(switchMap(() => (cnpjMudou ? this.service.atualizarCnpj(id, cnpj) : of(null))));
    } else {
      acao = this.service.criar(dados);
    }

    acao.subscribe({
      next: () => this.router.navigate(['/empresas']),
      error: (e) => {
        this.erro.set(this.mensagem(e, 'Ocorreu um erro ao salvar a empresa.'));
        this.salvando.set(false);
      },
    });
  }

  cancelar(): void {
    this.router.navigate(['/empresas']);
  }

  private montarRequisicao(): EmpresaRequest {
    const v = this.form.getRawValue();
    const texto = (s: string | null | undefined) => (s ?? '').trim();
    const data = v.dtConstituicao;
    return {
      razaoSocial: texto(v.razaoSocial),
      nomeFantasia: texto(v.nomeFantasia),
      cnpj: texto(v.cnpj).replace(/[^0-9A-Za-z]/g, '').toUpperCase(),
      tipoEmpresa: v.tipoEmpresa!,
      inscricaoEstadual: texto(v.inscricaoEstadual),
      // Envia só a data (sem fuso), para não "voltar um dia"
      dtConstituicao: data
        ? `${data.getFullYear()}-${String(data.getMonth() + 1).padStart(2, '0')}-${String(data.getDate()).padStart(2, '0')}`
        : null,
      // E-mail vazio iria reprovar no [EmailAddress] do backend
      email: texto(v.email) || null,
      telefoneComercial: texto(v.telefoneComercial),
      whatsapp: texto(v.whatsapp),
      site: texto(v.site),
      instagram: texto(v.instagram),
      facebook: texto(v.facebook),
      linkedin: texto(v.linkedin),
      tikTok: texto(v.tikTok),
      observacao: texto(v.observacao),
    };
  }

  private mensagem(erro: HttpErrorResponse, padrao: string): string {
    if (erro.error?.errors) {
      return Object.values(erro.error.errors as Record<string, string[]>).flat().join(' | ');
    }
    return erro.error?.message ?? erro.error?.mensagem ?? padrao;
  }
}
