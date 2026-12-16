import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  Catalogo,
  Comparativo,
  Cotacao,
  CotacaoRequest,
  ImportacaoResultado,
  Moeda,
  ResumoViagem,
  RoteiroPosicao,
  Viagem,
  ViagemCidade,
  ViagemCidadeAtividade,
  ViagemCidadeAtividadeRequest,
  ViagemCidadeRequest,
  ViagemDeslocamento,
  ViagemDeslocamentoRequest,
  ViagemItem,
  ViagemItemRequest,
  ViagemRequest,
} from '../models/viagem.model';

/** Cliente do ViagemController (Gestão de Viagens). */
@Injectable({ providedIn: 'root' })
export class ViagemService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/Viagem`;

  // Catálogos -----------------------------------------------------------------

  listarMoedas(): Observable<Moeda[]> {
    return this.http.get<Moeda[]>(`${this.baseUrl}/catalogos/moedas`);
  }

  listarTiposTransporte(): Observable<Catalogo[]> {
    return this.http.get<Catalogo[]>(`${this.baseUrl}/catalogos/tipos-transporte`);
  }

  listarCategorias(): Observable<Catalogo[]> {
    return this.http.get<Catalogo[]>(`${this.baseUrl}/catalogos/categorias`);
  }

  // Cotações ------------------------------------------------------------------

  registrarCotacao(dto: CotacaoRequest): Observable<Cotacao> {
    return this.http.post<Cotacao>(`${this.baseUrl}/nova-cotacao`, dto);
  }

  cotacoesAtuais(): Observable<Cotacao[]> {
    return this.http.get<Cotacao[]>(`${this.baseUrl}/cotacoes/atuais`);
  }

  historicoCotacoes(moedaId: number): Observable<Cotacao[]> {
    return this.http.get<Cotacao[]>(`${this.baseUrl}/cotacoes/historico/${moedaId}`);
  }

  // Viagens (projetos) --------------------------------------------------------

  listar(): Observable<Viagem[]> {
    return this.http.get<Viagem[]>(`${this.baseUrl}/pesquisar`);
  }

  obterPorId(id: string): Observable<Viagem> {
    return this.http.get<Viagem>(`${this.baseUrl}/obter-viagem-por-id/${id}`);
  }

  criar(dto: ViagemRequest): Observable<Viagem> {
    return this.http.post<Viagem>(`${this.baseUrl}/nova-viagem`, dto);
  }

  atualizar(id: string, dto: ViagemRequest): Observable<Viagem> {
    return this.http.put<Viagem>(`${this.baseUrl}/atualizar-viagem/${id}`, dto);
  }

  excluir(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/deletar-viagem/${id}`);
  }

  // Cidades -------------------------------------------------------------------

  listarCidades(projetoId: string): Observable<ViagemCidade[]> {
    return this.http.get<ViagemCidade[]>(`${this.baseUrl}/${projetoId}/cidades`);
  }

  criarCidade(projetoId: string, dto: ViagemCidadeRequest): Observable<ViagemCidade> {
    return this.http.post<ViagemCidade>(`${this.baseUrl}/${projetoId}/cidades`, dto);
  }

  atualizarCidade(id: string, dto: ViagemCidadeRequest): Observable<ViagemCidade> {
    return this.http.put<ViagemCidade>(`${this.baseUrl}/cidades/${id}`, dto);
  }

  excluirCidade(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/cidades/${id}`);
  }

  /** Nova ordem do roteiro inteiro (cidades e deslocamentos). */
  ordenarRoteiro(projetoId: string, posicoes: RoteiroPosicao[]): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${projetoId}/roteiro/ordem`, posicoes);
  }

  // O que fazer na cidade -----------------------------------------------------

  criarAtividade(cidadeId: string, dto: ViagemCidadeAtividadeRequest): Observable<ViagemCidadeAtividade> {
    return this.http.post<ViagemCidadeAtividade>(`${this.baseUrl}/cidades/${cidadeId}/atividades`, dto);
  }

  atualizarAtividade(id: string, dto: ViagemCidadeAtividadeRequest): Observable<ViagemCidadeAtividade> {
    return this.http.put<ViagemCidadeAtividade>(`${this.baseUrl}/atividades/${id}`, dto);
  }

  excluirAtividade(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/atividades/${id}`);
  }

  ordenarAtividades(cidadeId: string, ids: string[]): Observable<ViagemCidadeAtividade[]> {
    return this.http.put<ViagemCidadeAtividade[]>(`${this.baseUrl}/cidades/${cidadeId}/atividades/ordem`, ids);
  }

  // Deslocamentos -------------------------------------------------------------

  listarDeslocamentos(projetoId: string): Observable<ViagemDeslocamento[]> {
    return this.http.get<ViagemDeslocamento[]>(`${this.baseUrl}/${projetoId}/deslocamentos`);
  }

  criarDeslocamento(projetoId: string, dto: ViagemDeslocamentoRequest): Observable<ViagemDeslocamento> {
    return this.http.post<ViagemDeslocamento>(`${this.baseUrl}/${projetoId}/deslocamentos`, dto);
  }

  atualizarDeslocamento(id: string, dto: ViagemDeslocamentoRequest): Observable<ViagemDeslocamento> {
    return this.http.put<ViagemDeslocamento>(`${this.baseUrl}/deslocamentos/${id}`, dto);
  }

  excluirDeslocamento(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/deslocamentos/${id}`);
  }

  // Itens ---------------------------------------------------------------------

  listarItens(projetoId: string, moedas?: string[]): Observable<ViagemItem[]> {
    return this.http.get<ViagemItem[]>(`${this.baseUrl}/${projetoId}/itens`, { params: this.moedas(moedas) });
  }

  obterItem(id: string, moedas?: string[]): Observable<ViagemItem> {
    return this.http.get<ViagemItem>(`${this.baseUrl}/itens/${id}`, { params: this.moedas(moedas) });
  }

  criarItem(projetoId: string, dto: ViagemItemRequest): Observable<ViagemItem> {
    return this.http.post<ViagemItem>(`${this.baseUrl}/${projetoId}/itens`, dto);
  }

  atualizarItem(id: string, dto: ViagemItemRequest): Observable<ViagemItem> {
    return this.http.put<ViagemItem>(`${this.baseUrl}/itens/${id}`, dto);
  }

  excluirItem(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/itens/${id}`);
  }

  /** Marca como comprado e congela a cotação vigente. */
  comprarItem(id: string, dataCompra?: string | null): Observable<ViagemItem> {
    return this.http.patch<ViagemItem>(`${this.baseUrl}/itens/${id}/comprar`, { dataCompra: dataCompra ?? null });
  }

  /** Coloca o item nos totais (true) ou tira dele (false). */
  considerarItem(id: string, considerar: boolean): Observable<ViagemItem> {
    return this.http.patch<ViagemItem>(`${this.baseUrl}/itens/${id}/considerar`, { considerar });
  }

  /** Desmarca a compra; o item volta a flutuar com a cotação. */
  desmarcarItem(id: string): Observable<ViagemItem> {
    return this.http.patch<ViagemItem>(`${this.baseUrl}/itens/${id}/desmarcar`, {});
  }

  // IA ------------------------------------------------------------------------

  /** Lê PDF/imagem e/ou link com IA e devolve rascunhos (nada é gravado). */
  importarItem(projetoId: string, arquivo: File | null, link: string | null): Observable<ImportacaoResultado> {
    const form = new FormData();
    if (arquivo) form.append('arquivo', arquivo, arquivo.name);
    if (link) form.append('link', link);
    return this.http.post<ImportacaoResultado>(`${this.baseUrl}/${projetoId}/itens/importar`, form);
  }

  /** Transporte público até o endereço da cidade (só item comprado). Sem regerar, devolve o já salvo. */
  comoChegar(id: string, regerar = false): Observable<ViagemItem> {
    return this.http.post<ViagemItem>(`${this.baseUrl}/itens/${id}/como-chegar`, { regerar });
  }

  // Resumo e comparativo ------------------------------------------------------

  resumo(projetoId: string, moedas?: string[]): Observable<ResumoViagem> {
    return this.http.get<ResumoViagem>(`${this.baseUrl}/${projetoId}/resumo`, { params: this.moedas(moedas) });
  }

  /** Valor planejado em BRL de uma categoria na viagem; null ou 0 remove. */
  definirPlanejado(projetoId: string, categoriaId: number, valor: number | null): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${projetoId}/planejado/${categoriaId}`, { valor });
  }

  comparativo(projetoIds: string[], moeda?: string): Observable<Comparativo> {
    let params = new HttpParams().set('projetos', projetoIds.join(','));
    if (moeda) params = params.set('moeda', moeda);
    return this.http.get<Comparativo>(`${this.baseUrl}/comparativo`, { params });
  }

  private moedas(codigos?: string[]): HttpParams {
    return codigos?.length ? new HttpParams().set('moedas', codigos.join(',')) : new HttpParams();
  }
}
