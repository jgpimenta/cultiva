// core/services/autenticacao.service.ts
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, finalize, of, tap } from 'rxjs';
import { environment } from '../../../environments/environment';

/** Dados do usuário logado, lidos do token. */
export interface UsuarioDoToken {
  id: string;
  nome: string;
  email: string;
  administrador: boolean;
}

const CLAIM_ROLE = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';
const CLAIM_ID = 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier';

@Injectable({ providedIn: 'root' })
export class AutenticacaoService {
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

  salvarToken(token: string): void {
    localStorage.setItem(this.chaveToken, token);
  }

  obterToken(): string | null {
    return localStorage.getItem(this.chaveToken);
  }

  /** Tem token e ele ainda não expirou. */
  estaAutenticado(): boolean {
    const payload = this.lerPayload();
    if (!payload) {
      return false;
    }
    const expiraEm = Number(payload['exp']) * 1000;
    return !expiraEm || expiraEm > Date.now();
  }

  /**
   * Logoff completo:
   * 1. avisa o servidor, que invalida o token (e qualquer outro desta conta);
   * 2. apaga tudo que o Cultiva guardou no navegador;
   * 3. impede o Google de entrar de novo sozinho com a mesma conta.
   * Mesmo que o servidor não responda, a sessão local é encerrada.
   */
  logout(): Observable<unknown> {
    if (!this.obterToken()) {
      this.limparSessao();
      return of(null);
    }

    return this.http.post(`${this.apiUrl}/logout`, {}).pipe(
      catchError(() => of(null)),
      finalize(() => this.limparSessao())
    );
  }

  /** Apaga a sessão só no navegador (usado também quando o servidor recusa o token). */
  limparSessao(): void {
    localStorage.removeItem(this.chaveToken);
    sessionStorage.clear();
    window.google?.accounts.id.disableAutoSelect();
  }

  usuarioLogado(): UsuarioDoToken | null {
    const payload = this.lerPayload();
    if (!payload) {
      return null;
    }

    const role = payload[CLAIM_ROLE] ?? payload['role'];
    const roles: string[] = Array.isArray(role) ? role : role ? [role] : [];

    return {
      id: payload['sub'] ?? payload['nameid'] ?? payload[CLAIM_ID] ?? '',
      nome: payload['name'] ?? '',
      email: payload['email'] ?? '',
      administrador: roles.includes('Administrador'),
    };
  }

  ehAdministrador(): boolean {
    return this.usuarioLogado()?.administrador ?? false;
  }

  obterUsuarioLogadoId(): string | null {
    return this.usuarioLogado()?.id || null;
  }

  private lerPayload(): Record<string, any> | null {
    const token = this.obterToken();
    if (!token) {
      return null;
    }

    try {
      const base64 = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
      const json = decodeURIComponent(
        atob(base64)
          .split('')
          .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
          .join('')
      );
      return JSON.parse(json);
    } catch {
      return null;
    }
  }
}
