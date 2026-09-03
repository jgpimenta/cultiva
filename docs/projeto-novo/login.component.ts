// features/login/login.component.ts
import { Component, AfterViewInit, ViewChild, ElementRef } from '@angular/core';
import { Router } from '@angular/router';
import { AutenticacaoService } from '../../core/services/autenticacao.service';

@Component({
  selector: 'app-login',
  templateUrl: './login.component.html'
})
export class LoginComponent implements AfterViewInit {
  @ViewChild('googleButton', { static: true }) googleButton!: ElementRef<HTMLDivElement>;

  constructor(
    private autenticacaoService: AutenticacaoService,
    private router: Router
  ) {}

  ngAfterViewInit(): void {
    if (!window.google) {
      console.error('Script do Google Identity Services ainda não carregou.');
      return;
    }

    window.google.accounts.id.initialize({
      client_id: '797509305981-04etvlmtk3on2t8skbj57pj46c0eersm.apps.googleusercontent.com',
      callback: (resposta) => this.aoReceberCredencialGoogle(resposta.credential)
    });

    window.google.accounts.id.renderButton(this.googleButton.nativeElement, {
      theme: 'outline',
      size: 'large',
      text: 'signin_with',
      width: 300
    });
  }

  private aoReceberCredencialGoogle(credential: string): void {
    this.autenticacaoService.loginComGoogle(credential).subscribe({
      next: () => this.router.navigate(['/redes-sociais']),
      error: (erro) => console.error('Erro ao autenticar:', erro)
    });
  }
}