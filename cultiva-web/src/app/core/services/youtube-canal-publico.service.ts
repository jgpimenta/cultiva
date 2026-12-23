import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { YoutubeCanalPublico, YoutubeCanalPublicoColeta } from '../models/youtube-canal-publico.model';

@Injectable({ providedIn: 'root' })
export class YoutubeCanalPublicoService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/YoutubeCanais`;

  listar(): Observable<YoutubeCanalPublico[]> {
    return this.http.get<YoutubeCanalPublico[]>(this.baseUrl);
  }

  /** Cadastra pelo nome, @handle, link ou ID e já faz a primeira coleta. */
  cadastrar(canal: string): Observable<YoutubeCanalPublico> {
    return this.http.post<YoutubeCanalPublico>(this.baseUrl, { canal });
  }

  coletar(id: string): Observable<YoutubeCanalPublicoColeta> {
    return this.http.post<YoutubeCanalPublicoColeta>(`${this.baseUrl}/${id}/coletar`, {});
  }

  historico(id: string): Observable<YoutubeCanalPublicoColeta[]> {
    return this.http.get<YoutubeCanalPublicoColeta[]>(`${this.baseUrl}/${id}/coletas`);
  }

  remover(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
