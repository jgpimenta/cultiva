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
import { MatCheckboxModule } from '@angular/material/checkbox';
import { PostagemRedeSocialService } from '../../core/services/postagem-rede-social.service';
import { ProjetoService } from '../../core/services/projeto.service';
import { Projeto, podeEditarPostagens } from '../../core/models/projeto.model';
import {
  RedeSocial,
  StatusPostagem,
  FormatoPostagem,
  ObjetivoPostagem
} from '../../core/models/postagem-rede-social.model';

@Component({
  selector: 'app-postagem-rede-social-form',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDatepickerModule,
    MatButtonModule,
    MatIconModule,
    MatCheckboxModule
  ],
  templateUrl: './postagem-rede-social-form.component.html',
  styleUrls: ['./postagem-rede-social-form.component.scss']
})

export class PostagemRedeSocialFormComponent implements OnInit {
  form: FormGroup;
  projetos: Projeto[] = [];
  postagemId?: string;
  modoEdicao = false;
  mensagemErro: string | null = null;

  redeSocialEnum = RedeSocial;
  formatoPostagemEnum = FormatoPostagem;
  statusEnum = StatusPostagem;
  objetivoPostagemEnum = ObjetivoPostagem;

  constructor(
    private fb: FormBuilder,
    private postagemService: PostagemRedeSocialService,
    private projetoService: ProjetoService,
    private route: ActivatedRoute,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {
    this.form = this.fb.group({
      projetoId: [null, Validators.required],
      redeSocial: [null, Validators.required],
      dtPublicacao: [null],
      formatoDaPostagem: [null, Validators.required],
      titulo: ['', [Validators.required, Validators.maxLength(200)]],
      temaPauta: [''],
      link: [''],
      cta: [''],
      legenda: [''],
      objetivoDaPostagem: [null, Validators.required],
      status: [StatusPostagem.Planejado],
      criarCopiaInstagram: [false]
    });
  }

  private formatoPadraoPorRede: Record<number, FormatoPostagem> = {
    [RedeSocial.YouTube]: FormatoPostagem.Shorts,
    [RedeSocial.Instagram]: FormatoPostagem.Reels,
    [RedeSocial.X]: FormatoPostagem.Foto,
    [RedeSocial.TikTok]: FormatoPostagem.Video,
    [RedeSocial.Facebook]: FormatoPostagem.Foto,
    [RedeSocial.LinkedIn]: FormatoPostagem.Foto,
    [RedeSocial.Outro]: FormatoPostagem.Outro
  };

  ngOnInit(): void {
    this.projetoService.listar().subscribe({
      next: (projetos) => {
        // Só os projetos em que o usuário pode criar/editar postagens
        // (mais o projeto atual da postagem, para o campo não ficar vazio na edição)
        const projetoAtual = this.form.get('projetoId')?.value;
        this.projetos = projetos.filter((p) => podeEditarPostagens(p.minhaFuncao) || p.id === projetoAtual);
        this.cdr.detectChanges();
      },
      error: (err) => console.error('Erro ao carregar projetos:', err)
    });   
    
    this.postagemId = this.route.snapshot.paramMap.get('id') ?? undefined;
    this.modoEdicao = !!this.postagemId;

    if (this.modoEdicao && this.postagemId) {
      this.postagemService.obterPorId(this.postagemId).subscribe((postagem) => {
        this.form.patchValue(postagem);
      });
    }

    const projetoIdParam = this.route.snapshot.queryParamMap.get('projetoId');
    if (projetoIdParam) {
      this.form.patchValue({ projetoId: projetoIdParam });
    }

    this.form.get('redeSocial')?.valueChanges.subscribe((rede: RedeSocial) => {
      if (!this.modoEdicao) {
        const formatoPadrao = this.formatoPadraoPorRede[rede];
        if (formatoPadrao !== undefined) {
          this.form.get('formatoDaPostagem')?.setValue(formatoPadrao);
        }
      }
    });
  }

  salvar(): void {
    this.mensagemErro = null;
    
    console.log('Form válido?', this.form.valid);
    console.log('Valores:', this.form.value);
    console.log('Erros:', Object.keys(this.form.controls).reduce((acc: any, key) => {
      const errors = this.form.get(key)?.errors;
      if (errors) acc[key] = errors;
      return acc;
    }, {}));

    if (this.form.invalid) {
      this.form.markAllAsTouched();

      const errosDoForm = Object.keys(this.form.controls).reduce((acc: any, key) => {
        const errors = this.form.get(key)?.errors;
        if (errors) acc[key] = errors;
        return acc;
      }, {});

      const listaErros: string[] = [];
      Object.keys(errosDoForm).forEach((campo) => {
        const errosDoCampo = errosDoForm[campo];
        Object.keys(errosDoCampo).forEach((tipoErro) => {
          listaErros.push(`Campo ${campo}: ${tipoErro}`);
        });
      });

      this.mensagemErro = listaErros.join(' | ');
      this.cdr.detectChanges();
      return; // Para a execução e NÃO chama a API
    }

    const { criarCopiaInstagram, ...dados } = this.form.value;

    const acao = this.modoEdicao
      ? this.postagemService.atualizar(this.postagemId!, dados)
      : this.postagemService.criar(dados);

    acao.subscribe({
      next: () => {
        const deveCriarCopia =
          criarCopiaInstagram &&
          dados.redeSocial !== this.redeSocialEnum.Instagram;

        if (deveCriarCopia) {
          this.criarCopiaParaInstagram(dados);
        } else {
          this.router.navigate(['/redes-sociais']);
        }
      },
      error: (err) => {
        console.error('Erro retornado pela API:', err);

        if (err.error?.errors) {
          // Mapeia todos os erros da API, inclusive de campos que não estão no formulário
          const listaErros: string[] = [];

          Object.keys(err.error.errors).forEach((campo) => {
            const mensagens = err.error.errors[campo];
            if (Array.isArray(mensagens)) {
              listaErros.push(`${campo}: ${mensagens.join(', ')}`);
            } else {
              listaErros.push(`${campo}: ${mensagens}`);
            }
          });

          this.mensagemErro = listaErros.join(' | ');
        } else if (typeof err.error === 'string') {
          this.mensagemErro = err.error;
        } else if (err.error?.message) {
          this.mensagemErro = err.error.message;
        } else if (err.error?.title) {
          this.mensagemErro = err.error.title;
        } else {
          this.mensagemErro = 'Ocorreu um erro ao salvar a postagem.';
        }

        // Força a atualização da interface no Angular
        this.cdr.detectChanges();
      }
    });
  }

 private criarCopiaParaInstagram(dadosOriginais: any): void {
  const copia = {
    ...dadosOriginais,
    redeSocial: this.redeSocialEnum.Instagram,
    formatoDaPostagem: this.formatoPostagemEnum.Reels,
    legenda: '',
    cta: '',
    link: ''
  };

  this.postagemService.criar(copia).subscribe({
    next: () => this.router.navigate(['/redes-sociais']),
    error: (err) => {
      this.mensagemErro =
        err.error?.message ??
        'A postagem original foi salva, mas houve um erro ao criar a cópia para o Instagram.';

      this.cdr.detectChanges();
    }
  });
}

  cancelar(): void {
    this.router.navigate(['/redes-sociais']);
  }
}