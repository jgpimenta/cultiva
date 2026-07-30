// core/services/autenticacao.service.ts
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { UsuarioLogado } from '../models/usuario.model';

@Injectable({ providedIn: 'root' })
export class AutenticacaoService {
  private readonly apiUrl = 'http://localhost:5193/autenticacao';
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
}