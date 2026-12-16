import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Empresa, EmpresaRequest, EmpresaResumo } from '../models/empresa.model';

@Injectable({ providedIn: 'root' })
export class EmpresaService {
  private readonly baseUrl = `${environment.apiUrl}/Empresa`;

  constructor(private http: HttpClient) {}

  /** Todas as empresas (ativas e inativas) — tela de cadastro, só superadministrador. */
  listar(apenasAtivas = false): Observable<EmpresaResumo[]> {
    const params = new HttpParams().set('apenasAtivas', apenasAtivas);
    return this.http.get<EmpresaResumo[]>(`${this.baseUrl}/pesquisar`, { params });
  }

  /** Empresas ativas para escolher num projeto — qualquer usuário autenticado. */
  opcoes(): Observable<EmpresaResumo[]> {
    return this.http.get<EmpresaResumo[]>(`${this.baseUrl}/opcoes`);
  }

  obterPorId(id: string): Observable<Empresa> {
    return this.http.get<Empresa>(`${this.baseUrl}/obter-empresa-por-id/${id}`);
  }

  criar(dados: EmpresaRequest): Observable<Empresa> {
    return this.http.post<Empresa>(`${this.baseUrl}/nova-empresa`, dados);
  }

  atualizar(id: string, dados: Omit<EmpresaRequest, 'cnpj'>): Observable<Empresa> {
    return this.http.put<Empresa>(`${this.baseUrl}/atualizar-empresa/${id}`, dados);
  }

  atualizarCnpj(id: string, cnpj: string): Observable<void> {
    const params = new HttpParams().set('cnpj', cnpj);
    return this.http.patch<void>(`${this.baseUrl}/atualizar-cnpj/${id}`, null, { params });
  }

  ativar(id: string): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/ativar-empresa/${id}`, null);
  }

  desativar(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/desativar-empresa/${id}`);
  }

  excluir(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/deletar-empresa/${id}`);
  }
}
