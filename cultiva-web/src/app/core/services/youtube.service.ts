import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { YoutubeConta, YoutubeSincronizacaoResultado, YoutubeVideo } from '../models/youtube.model';

@Injectable({ providedIn: 'root' })
export class YoutubeService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/Youtube`;

  obterConta(projetoId: string): Observable<YoutubeConta> {
    return this.http.get<YoutubeConta>(`${this.baseUrl}/conta/${projetoId}`);
  }

  /** Endereço do Google para autorizar o acesso ao canal (pode ser outra conta Google). */
  urlConexao(projetoId: string): Observable<{ url: string }> {
    return this.http.get<{ url: string }>(`${this.baseUrl}/conectar/${projetoId}`);
  }

  desconectar(projetoId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/conta/${projetoId}`);
  }

  /** Busca os dados atualizados no YouTube (a API recusa com 409 se faz menos de 1 hora). */
  atualizar(projetoId: string): Observable<YoutubeSincronizacaoResultado> {
    return this.http.post<YoutubeSincronizacaoResultado>(`${this.baseUrl}/atualizar/${projetoId}`, {});
  }

  listarVideos(projetoId: string, tipo?: 'longos' | 'shorts'): Observable<YoutubeVideo[]> {
    let params = new HttpParams();
    if (tipo) params = params.set('tipo', tipo);
    return this.http.get<YoutubeVideo[]>(`${this.baseUrl}/videos/${projetoId}`, { params });
  }

  /** As últimas coletas de todos os vídeos: um item por coleta, da mais nova para a mais antiga em cada vídeo. */
  ultimasColetas(projetoId: string, tipo: 'longos' | 'shorts', quantidade: number): Observable<YoutubeVideo[]> {
    const params = new HttpParams().set('tipo', tipo).set('quantidade', quantidade);
    return this.http.get<YoutubeVideo[]>(`${this.baseUrl}/videos/${projetoId}/coletas`, { params });
  }

  historico(projetoId: string, videoId: string): Observable<YoutubeVideo[]> {
    return this.http.get<YoutubeVideo[]>(`${this.baseUrl}/videos/${projetoId}/${videoId}/historico`);
  }
}
