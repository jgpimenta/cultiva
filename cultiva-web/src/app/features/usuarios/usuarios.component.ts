// features/usuarios/usuarios.component.ts
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { GestaoUsuarioService, UsuarioGestao } from '../../core/services/gestao-usuario.service';
import { AutenticacaoService } from '../../core/services/autenticacao.service';
import { AlertComponent, PageHeaderComponent, StatusChipComponent } from '../../shared/ui/cv-ui';

@Component({
  selector: 'app-usuarios',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatSlideToggleModule,
    MatTooltipModule,
    MatProgressSpinnerModule,
    AlertComponent,
    PageHeaderComponent,
    StatusChipComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './usuarios.component.html',
  styleUrl: './usuarios.component.scss',
})
export class UsuariosComponent {
  private readonly service = inject(GestaoUsuarioService);
  private readonly fb = inject(FormBuilder);
  private readonly meuId = inject(AutenticacaoService).obterUsuarioLogadoId();

  readonly usuarios = signal<UsuarioGestao[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);
  readonly formularioAberto = signal(false);
  readonly salvando = signal(false);
  /** Usuário cuja linha está em modo de edição. */
  readonly editandoId = signal<string | null>(null);
  readonly busca = signal('');

  readonly filtrados = computed(() => {
    const termo = this.busca().trim().toLowerCase();
    if (!termo) {
      return this.usuarios();
    }
    return this.usuarios().filter(
      (u) => u.nome.toLowerCase().includes(termo) || u.email.toLowerCase().includes(termo)
    );
  });

  readonly totalAtivos = computed(() => this.usuarios().filter((u) => u.ativo).length);

  readonly novo = this.fb.nonNullable.group({
    nome: ['', [Validators.required, Validators.maxLength(200)]],
    email: ['', [Validators.required, Validators.email]],
    administrador: [false],
  });

  readonly edicao = this.fb.nonNullable.group({
    nome: ['', [Validators.required, Validators.maxLength(200)]],
    administrador: [false],
  });

  constructor() {
    this.carregar();
  }

  ehEu(usuario: UsuarioGestao): boolean {
    return usuario.id === this.meuId;
  }

  carregar(): void {
    this.carregando.set(true);
    this.service.listar().subscribe({
      next: (lista) => {
        this.usuarios.set(lista);
        this.carregando.set(false);
      },
      error: (e) => {
        this.erro.set(this.mensagem(e, 'Não foi possível carregar os usuários.'));
        this.carregando.set(false);
      },
    });
  }

  abrirFormulario(): void {
    this.novo.reset({ nome: '', email: '', administrador: false });
    this.formularioAberto.set(true);
    this.limparMensagens();
  }

  cadastrar(): void {
    if (this.novo.invalid) {
      this.novo.markAllAsTouched();
      return;
    }

    this.salvando.set(true);
    this.limparMensagens();
    this.service.cadastrar(this.novo.getRawValue()).subscribe({
      next: (usuario) => {
        this.usuarios.update((lista) => [usuario, ...lista]);
        this.formularioAberto.set(false);
        this.salvando.set(false);
        this.sucesso.set(`${usuario.nome} foi cadastrado. Ele já pode entrar com a conta Google de ${usuario.email}.`);
      },
      error: (e) => {
        this.erro.set(this.mensagem(e, 'Não foi possível cadastrar o usuário.'));
        this.salvando.set(false);
      },
    });
  }

  editar(usuario: UsuarioGestao): void {
    this.edicao.reset({ nome: usuario.nome, administrador: usuario.administrador });
    // Ninguém tira o próprio perfil de superadministrador
    if (this.ehEu(usuario)) {
      this.edicao.controls.administrador.disable();
    } else {
      this.edicao.controls.administrador.enable();
    }
    this.editandoId.set(usuario.id);
    this.limparMensagens();
  }

  cancelarEdicao(): void {
    this.editandoId.set(null);
  }

  salvarEdicao(usuario: UsuarioGestao): void {
    if (this.edicao.invalid) {
      this.edicao.markAllAsTouched();
      return;
    }

    this.salvando.set(true);
    this.service.atualizar(usuario.id, this.edicao.getRawValue()).subscribe({
      next: (atualizado) => {
        this.substituir(atualizado);
        this.editandoId.set(null);
        this.salvando.set(false);
        this.sucesso.set(
          atualizado.administrador !== usuario.administrador
            ? `Perfil de ${atualizado.nome} alterado. Ele precisará entrar de novo para o novo perfil valer.`
            : `${atualizado.nome} atualizado.`
        );
      },
      error: (e) => {
        this.erro.set(this.mensagem(e, 'Não foi possível salvar.'));
        this.salvando.set(false);
      },
    });
  }

  alternarAtivo(usuario: UsuarioGestao): void {
    const ativar = !usuario.ativo;
    if (!ativar && !confirm(`Desativar ${usuario.nome}? Ele sai do Cultiva na hora e não consegue mais entrar.`)) {
      return;
    }

    this.limparMensagens();
    this.service.alterarAtivo(usuario.id, ativar).subscribe({
      next: (atualizado) => {
        this.substituir(atualizado);
        this.sucesso.set(`${atualizado.nome} ${ativar ? 'foi reativado' : 'foi desativado'}.`);
      },
      error: (e) => this.erro.set(this.mensagem(e, 'Não foi possível alterar a situação do usuário.')),
    });
  }

  iniciais(nome: string): string {
    return nome
      .split(/\s+/)
      .filter(Boolean)
      .slice(0, 2)
      .map((p) => p[0].toUpperCase())
      .join('');
  }

  private substituir(atualizado: UsuarioGestao): void {
    this.usuarios.update((lista) => lista.map((u) => (u.id === atualizado.id ? atualizado : u)));
  }

  private limparMensagens(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }

  private mensagem(erro: HttpErrorResponse, padrao: string): string {
    return erro.error?.message ?? erro.error?.mensagem ?? padrao;
  }
}
