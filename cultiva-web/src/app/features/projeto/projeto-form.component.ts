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
import {
  FuncaoNoProjeto,
  NOMES_FUNCAO,
  Projeto,
  ProjetoStatus,
  ProjetoUsuario,
  TarefaPrioridade,
  TipoSegmento,
  podeEditarProjeto,
  podeGerenciarEquipe,
} from '../../core/models/projeto.model';
import { AutenticacaoService } from '../../core/services/autenticacao.service';
import { EmpresaService } from '../../core/services/empresa.service';
import { EmpresaResumo } from '../../core/models/empresa.model';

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

  /** Função do usuário logado neste projeto (no cadastro novo ele será o proprietário). */
  minhaFuncao: FuncaoNoProjeto | null = FuncaoNoProjeto.Proprietario;
  proprietarioNome?: string;
  membros: ProjetoUsuario[] = [];
  mensagemEquipe: string | null = null;
  adicionandoMembro = false;
  novoMembro: FormGroup;

  /** Funções que podem ser dadas a quem entra na equipe (proprietário é sempre quem criou). */
  readonly funcoesEquipe = [FuncaoNoProjeto.Gestor, FuncaoNoProjeto.Colaborador, FuncaoNoProjeto.Visualizador];
  readonly nomesFuncao = NOMES_FUNCAO;

  get podeEditar(): boolean {
    return podeEditarProjeto(this.minhaFuncao);
  }

  get podeGerenciarEquipe(): boolean {
    return podeGerenciarEquipe(this.minhaFuncao);
  }

  /** Empresas ativas para escolher a dona do projeto. */
  empresas: EmpresaResumo[] = [];

  segmentoEnum = TipoSegmento;
  statusEnum = ProjetoStatus;
  prioridadeEnum = TarefaPrioridade;

  constructor(
    private fb: FormBuilder,
    private projetoService: ProjetoService,
    private autenticacaoService: AutenticacaoService,
    private empresaService: EmpresaService,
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
      empresaId: [null as string | null, Validators.required],
      usuarioId: [null, Validators.required]
    });

    this.novoMembro = this.fb.group({
      email: ['', [Validators.required, Validators.email]],
      funcao: [FuncaoNoProjeto.Colaborador, Validators.required]
    });
  }

  ngOnInit(): void {
    this.projetoId = this.route.snapshot.paramMap.get('id') ?? undefined;
    this.modoEdicao = !!this.projetoId;

    const usuarioLogadoId = this.autenticacaoService.obterUsuarioLogadoId();
    if (usuarioLogadoId) {
      this.form.patchValue({ usuarioId: usuarioLogadoId });
    }

    this.carregarEmpresas();

    if (this.modoEdicao && this.projetoId) {
      this.projetoService.obterPorId(this.projetoId).subscribe({
        next: (projeto) => {
          this.form.patchValue(projeto);
          this.aplicarProjeto(projeto);
        },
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

  private carregarEmpresas(): void {
    this.empresaService.opcoes().subscribe({
      next: (lista) => {
        this.empresas = lista;
        const controle = this.form.get('empresaId')!;
        // Projeto novo com uma única empresa cadastrada: já vem selecionada
        if (!this.modoEdicao && !controle.value && lista.length === 1) {
          controle.setValue(lista[0].id);
        }
        this.cdr.detectChanges();
      },
      error: (err) => console.error('Erro ao carregar empresas:', err),
    });
  }

  /** Compara GUIDs sem diferenciar maiúsculas/minúsculas. */
  mesmaEmpresa = (a: string | null, b: string | null): boolean =>
    (a ?? '').toLowerCase() === (b ?? '').toLowerCase();

  private aplicarProjeto(projeto: Projeto): void {
    this.minhaFuncao = projeto.minhaFuncao ?? null;
    this.proprietarioNome = projeto.proprietarioNome;
    this.membros = projeto.usuariosDoProjeto ?? [];

    // Gestor/Proprietário editam; os demais só veem
    if (!this.podeEditar) {
      this.form.disable();
    }
    this.cdr.detectChanges();
  }

  adicionarMembro(): void {
    if (this.novoMembro.invalid || !this.projetoId) {
      this.novoMembro.markAllAsTouched();
      return;
    }

    const { email, funcao } = this.novoMembro.value;
    this.adicionandoMembro = true;
    this.mensagemEquipe = null;

    this.projetoService.adicionarMembro(this.projetoId, email, funcao).subscribe({
      next: (projeto) => {
        this.membros = projeto.usuariosDoProjeto ?? [];
        this.novoMembro.reset({ email: '', funcao: FuncaoNoProjeto.Colaborador });
        this.adicionandoMembro = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.mensagemEquipe = err.error?.message ?? 'Não foi possível adicionar o usuário.';
        this.adicionandoMembro = false;
        this.cdr.detectChanges();
      }
    });
  }

  removerMembro(membro: ProjetoUsuario): void {
    if (!this.projetoId || !confirm(`Remover ${membro.usuarioNome ?? membro.usuarioEmail} da equipe? Ele deixa de ver este projeto.`)) {
      return;
    }

    this.mensagemEquipe = null;
    this.projetoService.removerMembro(this.projetoId, membro.usuarioId).subscribe({
      next: (projeto) => {
        this.membros = projeto.usuariosDoProjeto ?? [];
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.mensagemEquipe = err.error?.message ?? 'Não foi possível remover o usuário.';
        this.cdr.detectChanges();
      }
    });
  }
}