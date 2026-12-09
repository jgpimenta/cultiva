import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import {
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { ProjetoService } from '../../core/services/projeto.service';
import { TipoSegmento, ProjetoStatus, TarefaPrioridade } from '../../core/models/projeto.model';
import { AutenticacaoService } from '../../core/services/autenticacao.service';

@Component({
  selector: 'app-projeto-form',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDatepickerModule,
    MatButtonModule,
    MatIconModule
  ],
  templateUrl: './projeto-form.component.html',
  styleUrls: ['./projeto-form.component.scss']
})
export class ProjetoFormComponent implements OnInit {
  form: FormGroup;
  projetoId?: string;
  modoEdicao = false;
  mensagemErro: string | null = null;

  segmentoEnum = TipoSegmento;
  statusEnum = ProjetoStatus;
  prioridadeEnum = TarefaPrioridade;

  constructor(
    private fb: FormBuilder,
    private projetoService: ProjetoService,
    private autenticacaoService: AutenticacaoService,
    private route: ActivatedRoute,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {
    this.form = this.fb.group({
      titulo: ['', [Validators.required, Validators.maxLength(200)]],
      descricao: [''],
      numeroSalic: [''],
      resumo: [''],
      modalidades: [''],
      objetivo: [''],
      justificativa: [''],
      metodologia: [''],
      segmento: [null, Validators.required],
      status: [null],
      prioridade: [null],
      dtPrevistaInicio: [null],
      dtPrevistaFim: [null],
      publicoEstimado: [null],
      empresaId: ['E6C36124-27D7-4B8C-AC0B-379087A11A58'],
      usuarioId: [null, Validators.required]
    });
  }

  ngOnInit(): void {
    this.projetoId = this.route.snapshot.paramMap.get('id') ?? undefined;
    this.modoEdicao = !!this.projetoId;

    const usuarioLogadoId = this.autenticacaoService.obterUsuarioLogadoId();
    if (usuarioLogadoId) {
      this.form.patchValue({ usuarioId: usuarioLogadoId });
    }

    if (this.modoEdicao && this.projetoId) {
      this.projetoService.obterPorId(this.projetoId).subscribe({
        next: (projeto) => this.form.patchValue(projeto),
        error: (err) => {
          console.error('Erro ao carregar projeto:', err);
          this.mensagemErro = 'Não foi possível carregar os dados do projeto.';
          this.cdr.detectChanges();
        }
      });
    }
  }

  salvar(): void {
    this.mensagemErro = null;

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.mensagemErro = 'Preencha todos os campos obrigatórios.';
      this.cdr.detectChanges();
      return;
    }

    const dados = this.form.value;

    const acao = this.modoEdicao
      ? this.projetoService.atualizar(this.projetoId!, dados)
      : this.projetoService.criar(dados);

    acao.subscribe({
      next: () => this.router.navigate(['/projetos']),
      error: (err) => {
        console.error('Erro retornado pela API:', err);

        if (err.error?.errors) {
          const listaErros: string[] = [];
          Object.keys(err.error.errors).forEach((campo) => {
            const mensagens = err.error.errors[campo];
            listaErros.push(
              Array.isArray(mensagens) ? `${campo}: ${mensagens.join(', ')}` : `${campo}: ${mensagens}`
            );
          });
          this.mensagemErro = listaErros.join(' | ');
        } else if (typeof err.error === 'string') {
          this.mensagemErro = err.error;
        } else if (err.error?.message) {
          this.mensagemErro = err.error.message;
        } else {
          this.mensagemErro = 'Ocorreu um erro ao salvar o projeto.';
        }

        this.cdr.detectChanges();
      }
    });
  }

  cancelar(): void {
    this.router.navigate(['/projetos']);
  }
}