// features/login/login.component.ts
import { AfterViewInit, Component, ElementRef, ViewChild, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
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

  readonly mensagemErro = signal<string | null>(null);

  ngAfterViewInit(): void {
    if (!window.google) {
      this.mensagemErro.set('Não foi possível carregar o login do Google. Atualize a página.');
      return;
    }

    window.google.accounts.id.initialize({
      client_id: '797509305981-04etvlmtk3on2t8skbj57pj46c0eersm.apps.googleusercontent.com',
      callback: (resposta) => this.aoReceberCredencialGoogle(resposta.credential),
    });

    window.google.accounts.id.renderButton(this.googleButton.nativeElement, {
      theme: 'outline',
      size: 'large',
      text: 'signin_with',
      width: 300,
    });
  }

  private aoReceberCredencialGoogle(credential: string): void {
    this.mensagemErro.set(null);

    this.autenticacaoService.loginComGoogle(credential).subscribe({
      next: () => this.router.navigate(['/projetos']),
      error: (erro) => {
        console.error('Erro ao autenticar:', erro);
        this.mensagemErro.set('Não foi possível entrar. Tente novamente.');
      },
    });
  }
}
