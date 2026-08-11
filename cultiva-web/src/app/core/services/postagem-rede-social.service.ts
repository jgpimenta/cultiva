import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
//import { environment } from '../../../environments/environment';
import {
  PostagemRedeSocial,
  PostagemRedeSocialRequest,
  RedeSocial,
  StatusPostagem,
  TipoConteudoPostagem
} from '../models/postagem-rede-social.model';

@Injectable({
  providedIn: 'root'
})
export class PostagemRedeSocialService {
  //private readonly baseUrl = `${environment.apiUrl}/PostagemRedeSocial`;
  private readonly baseUrl = 'http://localhost:5193/PostagemRedeSocial';

  constructor(private http: HttpClient) {}

  criar(dto: PostagemRedeSocialRequest): Observable<PostagemRedeSocial> {
    return this.http.post<PostagemRedeSocial>(`${this.baseUrl}/nova-postagem`, dto);
  }

  atualizar(id: string, dto: PostagemRedeSocialRequest): Observable<PostagemRedeSocial> {
    return this.http.put<PostagemRedeSocial>(`${this.baseUrl}/atualizar-postagem/${id}`, dto);
  }

  obterPorId(id: string): Observable<PostagemRedeSocial> {
    return this.http.get<PostagemRedeSocial>(`${this.baseUrl}/obter-postagem-por-id/${id}`);
  }

  pesquisar(filtros: {
    projetoId?: string;
    redeSocial?: RedeSocial;
    status?: StatusPostagem;
    tipoConteudo?: TipoConteudoPostagem;
    dtInicio?: string;
    dtFim?: string;
  }): Observable<PostagemRedeSocial[]> {
    let params = new HttpParams();

    Object.entries(filtros).forEach(([chave, valor]) => {
      if (valor !== undefined && valor !== null && valor !== '') {
        params = params.set(chave, valor.toString());
      }
    });

    return this.http.get<PostagemRedeSocial[]>(`${this.baseUrl}/pesquisar`, { params });
  }

  alterarStatus(id: string, novoStatus: StatusPostagem): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/status/${id}`, novoStatus);
  }

  deletar(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/deletar-postagem/${id}`);
  }
}