import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  StudioAgenteStatus,
  StudioConfiguracao,
  StudioEtapa,
  StudioEtapaAtualizar,
  StudioEtapaModelo,
  StudioFase,
  StudioMetadados,
  StudioMetadadosProposta,
  StudioProducao,
  StudioProducaoAtualizar,
  StudioProducaoCriar,
  StudioProducaoResumo,
  StudioTranscricao,
} from '../models/studio.model';

/** Cliente do StudioController (workflow de produção de vídeos). */
@Injectable({ providedIn: 'root' })
export class StudioService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/Studio`;

  // Vídeos --------------------------------------------------------------------

  listar(): Observable<StudioProducaoResumo[]> {
    return this.http.get<StudioProducaoResumo[]>(`${this.baseUrl}/producoes`);
  }

  obter(id: string): Observable<StudioProducao> {
    return this.http.get<StudioProducao>(`${this.baseUrl}/producoes/${id}`);
  }

  criar(dto: StudioProducaoCriar): Observable<StudioProducao> {
    return this.http.post<StudioProducao>(`${this.baseUrl}/producoes`, dto);
  }

  atualizar(id: string, dto: StudioProducaoAtualizar): Observable<StudioProducaoResumo> {
    return this.http.put<StudioProducaoResumo>(`${this.baseUrl}/producoes/${id}`, dto);
  }

  excluir(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/producoes/${id}`);
  }

  // Título, descrição e capítulos ----------------------------------------------

  salvarMetadados(id: string, dto: StudioMetadados): Observable<StudioMetadados> {
    return this.http.put<StudioMetadados>(`${this.baseUrl}/producoes/${id}/metadados`, dto);
  }

  gerarMetadados(id: string, dto: { instrucoes: string | null; prompt: string | null }): Observable<StudioMetadadosProposta> {
    return this.http.post<StudioMetadadosProposta>(`${this.baseUrl}/producoes/${id}/metadados/gerar`, dto);
  }

  // Etapas --------------------------------------------------------------------

  criarEtapa(producaoId: string, dto: { nome: string; fase: StudioFase }): Observable<StudioEtapa> {
    return this.http.post<StudioEtapa>(`${this.baseUrl}/producoes/${producaoId}/etapas`, dto);
  }

  salvarEtapa(id: string, dto: StudioEtapaAtualizar): Observable<StudioEtapa> {
    return this.http.put<StudioEtapa>(`${this.baseUrl}/etapas/${id}`, dto);
  }

  excluirEtapa(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/etapas/${id}`);
  }

  // Transcrição ---------------------------------------------------------------

  obterTranscricao(producaoId: string): Observable<StudioTranscricao | null> {
    return this.http.get<StudioTranscricao | null>(`${this.baseUrl}/producoes/${producaoId}/transcricao`);
  }

  pedirTranscricao(producaoId: string, caminho: string): Observable<StudioTranscricao> {
    return this.http.post<StudioTranscricao>(`${this.baseUrl}/producoes/${producaoId}/transcricao`, { caminho });
  }

  cancelarTranscricao(producaoId: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/producoes/${producaoId}/transcricao/cancelar`, {});
  }

  // Modelo do workflow ---------------------------------------------------------

  listarModelos(): Observable<StudioEtapaModelo[]> {
    return this.http.get<StudioEtapaModelo[]>(`${this.baseUrl}/modelos`);
  }

  salvarModelos(lista: StudioEtapaModelo[]): Observable<StudioEtapaModelo[]> {
    return this.http.put<StudioEtapaModelo[]>(`${this.baseUrl}/modelos`, lista);
  }

  // Configuração e agente -----------------------------------------------------

  obterConfiguracao(): Observable<StudioConfiguracao> {
    return this.http.get<StudioConfiguracao>(`${this.baseUrl}/configuracao`);
  }

  salvarConfiguracao(dto: Pick<StudioConfiguracao, 'instrucoesCanal' | 'rodapeDescricao'>): Observable<StudioConfiguracao> {
    return this.http.put<StudioConfiguracao>(`${this.baseUrl}/configuracao`, dto);
  }

  salvarPromptMetadados(prompt: string | null): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/configuracao/prompt-metadados`, { prompt });
  }

  gerarToken(): Observable<{ token: string }> {
    return this.http.post<{ token: string }>(`${this.baseUrl}/configuracao/token`, {});
  }

  statusAgente(): Observable<StudioAgenteStatus> {
    return this.http.get<StudioAgenteStatus>(`${this.baseUrl}/agente/status`);
  }
}
