// core/services/autenticacao.service.ts
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { UsuarioLogado } from '../models/usuario.model';

@Injectable({ providedIn: 'root' })
export class AutenticacaoService {
  // private readonly apiUrl = 'http://localhost:5193/autenticacao';
  private readonly apiUrl = `${environment.apiUrl}/autenticacao`;
  private readonly chaveToken = 'cultiva_token';

  constructor(private http: HttpClient) {}

  loginComGoogle(idToken: string): Observable<string> {
    return this.http.post(`${this.apiUrl}/cadastro/google`, { googleIdToken: idToken }, { responseType: 'text' })
      .pipe(tap(token => this.salvarToken(token)));
  }

  verPerfil(): Observable<any> {
    return this.http.get(`${this.apiUrl}/ver-perfil`);
  }

  ngOnInit(): void {
    this.verPerfil().subscribe({
      next: (dados) => console.log('Perfil retornado:', dados),
      error: (erro) => console.error('Erro ao chamar endpoint protegido:', erro)
    });
  }

  salvarToken(token: string): void {
    localStorage.setItem(this.chaveToken, token);
  }

  obterToken(): string | null {
    return localStorage.getItem(this.chaveToken);
  }

  estaAutenticado(): boolean {
    return !!this.obterToken();
  }

  logout(): void {
    localStorage.removeItem(this.chaveToken);
  }

  obterUsuarioLogadoId(): string | null {
    const token = this.obterToken();
    if (!token) return null;

    try {
      const payload = this.decodificarToken(token);
      console.log('Payload do token:', payload); // temporário, remova depois de confirmar a claim certa

      return (
        payload['sub'] ??
        payload['nameid'] ??
        payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ??
        null
      );
    } catch {
      return null;
    }
  }  

  private decodificarToken(token: string): any {
    const base64Url = token.split('.')[1];
    const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
    const jsonPayload = decodeURIComponent(
      atob(base64)
        .split('')
        .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    );
    return JSON.parse(jsonPayload);
  }
}