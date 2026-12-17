import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  Intervalo,
  StudioAgenteStatus,
  StudioClipe,
  StudioClipeClassificacao,
  StudioClipeDetalhe,
  StudioConfiguracao,
  StudioGravacao,
  StudioRoteiroGerar,
  StudioRoteiroProposta,
  StudioRoteiroRevisao,
  StudioSequenciaItem,
  StudioShortSugestao,
  StudioTarefa,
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

  // Roteiro com IA ------------------------------------------------------------

  gerarRoteiro(videoId: string, dto: StudioRoteiroGerar): Observable<StudioRoteiroProposta> {
    return this.http.post<StudioRoteiroProposta>(`${this.baseUrl}/videos/${videoId}/roteiro/gerar`, dto);
  }

  revisarRoteiro(videoId: string, dto: StudioRoteiroGerar): Observable<StudioRoteiroRevisao> {
    return this.http.post<StudioRoteiroRevisao>(`${this.baseUrl}/videos/${videoId}/roteiro/revisar`, dto);
  }

  // Configuração e agente -----------------------------------------------------

  obterConfiguracao(): Observable<StudioConfiguracao> {
    return this.http.get<StudioConfiguracao>(`${this.baseUrl}/configuracao`);
  }

  salvarConfiguracao(dto: Pick<StudioConfiguracao, 'instrucoesCanal' | 'limiarSilencio' | 'respiro'>): Observable<StudioConfiguracao> {
    return this.http.put<StudioConfiguracao>(`${this.baseUrl}/configuracao`, dto);
  }

  gerarToken(): Observable<{ token: string }> {
    return this.http.post<{ token: string }>(`${this.baseUrl}/configuracao/token`, {});
  }

  statusAgente(): Observable<StudioAgenteStatus> {
    return this.http.get<StudioAgenteStatus>(`${this.baseUrl}/agente/status`);
  }

  // Gravações e clipes --------------------------------------------------------

  listarGravacoes(ideiaId: string): Observable<StudioGravacao[]> {
    return this.http.get<StudioGravacao[]>(`${this.baseUrl}/ideias/${ideiaId}/gravacoes`);
  }

  importarGravacao(ideiaId: string, caminhoPasta: string): Observable<StudioGravacao> {
    return this.http.post<StudioGravacao>(`${this.baseUrl}/ideias/${ideiaId}/gravacoes`, { caminhoPasta });
  }

  reprocessarGravacao(id: string, retranscrever = false): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/gravacoes/${id}/reprocessar?retranscrever=${retranscrever}`, {});
  }

  excluirGravacao(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/gravacoes/${id}`);
  }

  limparArquivos(ideiaId: string): Observable<StudioTarefa> {
    return this.http.post<StudioTarefa>(`${this.baseUrl}/ideias/${ideiaId}/limpar`, {});
  }

  listarClipes(ideiaId: string): Observable<StudioClipe[]> {
    return this.http.get<StudioClipe[]>(`${this.baseUrl}/ideias/${ideiaId}/clipes`);
  }

  obterClipe(id: string): Observable<StudioClipeDetalhe> {
    return this.http.get<StudioClipeDetalhe>(`${this.baseUrl}/clipes/${id}`);
  }

  atualizarClipe(id: string, dto: { classificacao: StudioClipeClassificacao; nota: number | null; observacao: string | null }): Observable<StudioClipe> {
    return this.http.put<StudioClipe>(`${this.baseUrl}/clipes/${id}`, dto);
  }

  // Sequência, exportação e shorts --------------------------------------------

  obterSequencia(videoId: string): Observable<StudioSequenciaItem[]> {
    return this.http.get<StudioSequenciaItem[]>(`${this.baseUrl}/videos/${videoId}/sequencia`);
  }

  salvarSequencia(videoId: string, itens: StudioSequenciaItem[]): Observable<StudioSequenciaItem[]> {
    const corpo = itens.map((i, k) => ({
      clipeId: i.clipeId,
      ordem: k + 1,
      inicio: i.inicio,
      fim: i.fim,
      cortes: i.cortes as Intervalo[],
      papel: i.papel,
      enquadramentoX: i.enquadramentoX,
      rotulo: i.rotulo,
    }));
    return this.http.put<StudioSequenciaItem[]>(`${this.baseUrl}/videos/${videoId}/sequencia`, corpo);
  }

  exportar(videoId: string, dto: { normalizarVolume: boolean; gerarSrt: boolean }): Observable<StudioTarefa> {
    return this.http.post<StudioTarefa>(`${this.baseUrl}/videos/${videoId}/exportar`, dto);
  }

  sugerirShorts(videoId: string): Observable<StudioShortSugestao[]> {
    return this.http.post<StudioShortSugestao[]>(`${this.baseUrl}/videos/${videoId}/sugerir-shorts`, {});
  }

  aceitarShort(videoId: string, s: Pick<StudioShortSugestao, 'clipeId' | 'inicio' | 'fim' | 'titulo'>): Observable<StudioVideo> {
    return this.http.post<StudioVideo>(`${this.baseUrl}/videos/${videoId}/aceitar-short`, s);
  }

  // Tarefas -------------------------------------------------------------------

  listarTarefas(referenciaId?: string): Observable<StudioTarefa[]> {
    const q = referenciaId ? `?referenciaId=${referenciaId}` : '';
    return this.http.get<StudioTarefa[]>(`${this.baseUrl}/tarefas${q}`);
  }

  cancelarTarefa(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/tarefas/${id}/cancelar`, {});
  }
}
