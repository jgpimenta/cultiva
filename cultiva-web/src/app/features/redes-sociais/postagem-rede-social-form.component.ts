import { Component, OnInit } from '@angular/core';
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
import { PostagemRedeSocialService } from '../../core/services/postagem-rede-social.service';
import {
  RedeSocial,
  StatusPostagem,
  TipoConteudoPostagem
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
    MatButtonModule
  ],
  templateUrl: './postagem-rede-social-form.component.html',
  styleUrls: ['./postagem-rede-social-form.component.scss']
})
export class PostagemRedeSocialFormComponent implements OnInit {
  form: FormGroup;
  postagemId?: string;
  modoEdicao = false;

  redeSocialEnum = RedeSocial;
  tipoConteudoEnum = TipoConteudoPostagem;
  statusEnum = StatusPostagem;

  constructor(
    private fb: FormBuilder,
    private postagemService: PostagemRedeSocialService,
    private route: ActivatedRoute,
    private router: Router
  ) {
    this.form = this.fb.group({
      projetoId: ['', Validators.required],
      redeSocial: [null, Validators.required],
      dtPublicacao: [null, Validators.required],
      tipoConteudo: [null, Validators.required],
      titulo: ['', [Validators.required, Validators.maxLength(200)]],
      descricao: [''],
      status: [StatusPostagem.Planejado]
    });
  }

  ngOnInit(): void {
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
  }

  salvar(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const dados = this.form.value;

    const acao = this.modoEdicao
      ? this.postagemService.atualizar(this.postagemId!, dados)
      : this.postagemService.criar(dados);

    acao.subscribe(() => this.router.navigate(['/redes-sociais']));
  }

  cancelar(): void {
    this.router.navigate(['/redes-sociais']);
  }
}