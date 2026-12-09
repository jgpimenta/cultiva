import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

/** Usuário na tela de usuários do superadministrador. */
export interface UsuarioGestao {
  id: string;
  nome: string;
  email: string;
  administrador: boolean;
  ativo: boolean;
  /** Já entrou pelo menos uma vez com o Google. */
  jaEntrou: boolean;
  avatarUrl?: string;
  dtCriacao: string;
}

@Injectable({ providedIn: 'root' })
export class GestaoUsuarioService {
  private readonly baseUrl = `${environment.apiUrl}/gestao-usuarios`;

  constructor(private http: HttpClient) {}

  listar(): Observable<UsuarioGestao[]> {
    return this.http.get<UsuarioGestao[]>(this.baseUrl);
  }

  cadastrar(dados: { nome: string; email: string; administrador: boolean }): Observable<UsuarioGestao> {
    return this.http.post<UsuarioGestao>(this.baseUrl, dados);
  }

  atualizar(id: string, dados: { nome: string; administrador: boolean }): Observable<UsuarioGestao> {
    return this.http.put<UsuarioGestao>(`${this.baseUrl}/${id}`, dados);
  }

  alterarAtivo(id: string, ativo: boolean): Observable<UsuarioGestao> {
    return this.http.patch<UsuarioGestao>(`${this.baseUrl}/${id}/ativo`, { ativo });
  }
}
