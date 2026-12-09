import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { FuncaoNoProjeto, Projeto, ProjetoRequest, ProjetoStatus, TipoSegmento } from '../models/projeto.model';

@Injectable({
  providedIn: 'root'
})
export class ProjetoService {
  private readonly baseUrl = `${environment.apiUrl}/Projeto`;

  constructor(private http: HttpClient) {}

  criar(projeto: ProjetoRequest): Observable<Projeto> {
    return this.http.post<Projeto>(`${this.baseUrl}/novo-projeto`, projeto);
  }

  atualizar(id: string, projeto: ProjetoRequest): Observable<Projeto> {
    return this.http.put<Projeto>(`${this.baseUrl}/atualizar-projeto/${id}`, projeto);
  }

  obterPorId(id: string): Observable<Projeto> {
    return this.http.get<Projeto>(`${this.baseUrl}/obter-projeto-por-id/${id}`);
  }

  pesquisar(filtros?: {
    resumo?: string;
    segmento?: TipoSegmento;
    titulo?: string;
    status?: ProjetoStatus;
    usuario?: string;
    empresa?: string;
  }): Observable<Projeto[]> {
    let params = new HttpParams();

    if (filtros) {
      Object.keys(filtros).forEach((chave) => {
        const valor = (filtros as any)[chave];
        if (valor !== undefined && valor !== null && valor !== '') {
          params = params.set(chave, valor);
        }
      });
    }

    return this.http.get<Projeto[]>(`${this.baseUrl}/pesquisar`, { params });
  }

  deletar(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/deletar-projeto/${id}`);
  }

  ativar(id: string): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/ativar-projeto/${id}`, {});
  }

  alterarStatus(id: string, novoStatus: ProjetoStatus, observacao?: string): Observable<Projeto> {
    return this.http.patch<Projeto>(`${this.baseUrl}/status/${id}`, {
      novoStatus,
      observacao
    });
  }

  /** Adiciona à equipe um usuário já cadastrado, pelo e-mail. */
  adicionarMembro(projetoId: string, email: string, funcao: FuncaoNoProjeto): Observable<Projeto> {
    return this.http.post<Projeto>(`${this.baseUrl}/equipe/${projetoId}`, { email, funcao });
  }

  removerMembro(projetoId: string, usuarioId: string): Observable<Projeto> {
    return this.http.delete<Projeto>(`${this.baseUrl}/usuarios/${projetoId}/${usuarioId}`);
  }

  listar(): Observable<Projeto[]> {
    return this.pesquisar();
  }
}