// features/login/login.component.ts
import { AfterViewInit, Component, ElementRef, NgZone, ViewChild, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import { AutenticacaoService } from '../../core/services/autenticacao.service';
import { AlertComponent } from '../../shared/ui/cv-ui';

@Component({
  selector: 'app-login',
  imports: [AlertComponent],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent implements AfterViewInit {
  @ViewChild('googleButton', { static: true }) googleButton!: ElementRef<HTMLDivElement>;

  private readonly autenticacaoService = inject(AutenticacaoService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly zone = inject(NgZone);

  readonly mensagemErro = signal<string | null>(null);
  readonly mensagemAviso = signal<string | null>(null);

  constructor() {
    if (this.route.snapshot.queryParamMap.get('motivo') === 'sessao') {
      this.mensagemAviso.set('Sua sessão foi encerrada. Entre novamente.');
    }

    // Já logado (token válido): vai direto para o sistema
    if (this.autenticacaoService.estaAutenticado()) {
      this.router.navigate(['/projetos']);
    }
  }

  ngAfterViewInit(): void {
    if (!window.google) {
      this.mensagemErro.set('Não foi possível carregar o login do Google. Atualize a página.');
      return;
    }

    window.google.accounts.id.initialize({
      client_id: '797509305981-04etvlmtk3on2t8skbj57pj46c0eersm.apps.googleusercontent.com',
      callback: (resposta) => this.zone.run(() => this.aoReceberCredencialGoogle(resposta.credential)),
      auto_select: false,
    });

    window.google.accounts.id.renderButton(this.googleButton.nativeElement, {
      theme: 'outline',
      size: 'large',
      text: 'signin_with',
      // Cabe no cartão em qualquer celular (o Google aceita de 200 a 400 px)
      width: Math.max(200, Math.min(300, this.googleButton.nativeElement.clientWidth || 300)),
    });
  }

  private aoReceberCredencialGoogle(credential: string): void {
    this.mensagemErro.set(null);
    this.mensagemAviso.set(null);

    this.autenticacaoService.loginComGoogle(credential).subscribe({
      next: () => this.router.navigate(['/projetos']),
      error: (erro: HttpErrorResponse) => {
        this.autenticacaoService.limparSessao();
        this.mensagemErro.set(this.mensagemDoErro(erro));
      },
    });
  }

  /** A API devolve { mensagem } (texto, porque a chamada usa responseType 'text'). */
  private mensagemDoErro(erro: HttpErrorResponse): string {
    if (erro.status === 0) {
      return 'Não foi possível falar com o servidor. Verifique a conexão e tente novamente.';
    }

    try {
      const corpo = typeof erro.error === 'string' ? JSON.parse(erro.error) : erro.error;
      if (corpo?.mensagem) {
        return corpo.mensagem;
      }
    } catch {
      // corpo não é JSON: usa a mensagem padrão
    }

    return 'Não foi possível entrar. Tente novamente.';
  }
}
