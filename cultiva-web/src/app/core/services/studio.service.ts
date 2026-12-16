import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  StudioIdeia,
  StudioIdeiaRequest,
  StudioIdeiaStatus,
  StudioVideo,
  StudioVideoAtualizar,
  StudioVideoCriar,
} from '../models/studio.model';

/** Cliente do StudioController (Cultiva Studio). */
@Injectable({ providedIn: 'root' })
export class StudioService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/Studio`;

  // Ideias --------------------------------------------------------------------

  listarIdeias(): Observable<StudioIdeia[]> {
    return this.http.get<StudioIdeia[]>(`${this.baseUrl}/ideias`);
  }

  obterIdeia(id: string): Observable<StudioIdeia> {
    return this.http.get<StudioIdeia>(`${this.baseUrl}/ideias/${id}`);
  }

  criarIdeia(dto: StudioIdeiaRequest): Observable<StudioIdeia> {
    return this.http.post<StudioIdeia>(`${this.baseUrl}/ideias`, dto);
  }

  atualizarIdeia(id: string, dto: StudioIdeiaRequest): Observable<StudioIdeia> {
    return this.http.put<StudioIdeia>(`${this.baseUrl}/ideias/${id}`, dto);
  }

  alterarStatusIdeia(id: string, status: StudioIdeiaStatus): Observable<StudioIdeia> {
    return this.http.put<StudioIdeia>(`${this.baseUrl}/ideias/${id}/status`, { status });
  }

  excluirIdeia(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/ideias/${id}`);
  }

  // Vídeos --------------------------------------------------------------------

  criarVideo(ideiaId: string, dto: StudioVideoCriar): Observable<StudioVideo> {
    return this.http.post<StudioVideo>(`${this.baseUrl}/ideias/${ideiaId}/videos`, dto);
  }

  obterVideo(id: string): Observable<StudioVideo> {
    return this.http.get<StudioVideo>(`${this.baseUrl}/videos/${id}`);
  }

  atualizarVideo(id: string, dto: StudioVideoAtualizar): Observable<StudioVideo> {
    return this.http.put<StudioVideo>(`${this.baseUrl}/videos/${id}`, dto);
  }

  excluirVideo(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/videos/${id}`);
  }
}
