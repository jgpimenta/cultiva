// Modelos do módulo Gestão de Viagens (mesmos DTOs do ViagemController da API).
// Datas "DateOnly" chegam e vão como 'yyyy-MM-dd'; "DateTimeOffset" como ISO 8601.

// ----------------------------------------------------------------------------
// Catálogos
// ----------------------------------------------------------------------------

export interface Moeda {
  id: number;
  codigo: string;
  nome: string;
  simbolo: string;
}

export interface Catalogo {
  id: number;
  nome: string;
}

// ----------------------------------------------------------------------------
// Cotações (taxa = quantos BRL vale 1 unidade da moeda)
// ----------------------------------------------------------------------------

export interface CotacaoRequest {
  moedaId: number;
  taxa: number;
  dataHoraRegistro?: string | null;
}

export interface Cotacao {
  id: string;
  moedaId: number;
  codigo: string;
  taxa: number;
  dataHoraRegistro: string;
}

// ----------------------------------------------------------------------------
// Projeto de viagem
// ----------------------------------------------------------------------------

/** Taxa fixa de uma moeda na viagem (viagens que já aconteceram). */
export interface CotacaoFixa {
  moedaId: number;
  codigo?: string | null;
  /** Quantos BRL vale 1 unidade da moeda nesta viagem. */
  taxa: number;
}

export interface ViagemRequest {
  nome: string;
  dataInicio?: string | null;
  dataFim?: string | null;
  /** Vazio = usa as cotações atuais. Ao atualizar, substitui a lista anterior. */
  cotacoesFixas?: CotacaoFixa[];
}

export interface Viagem {
  id: string;
  nome: string;
  dataInicio?: string | null;
  dataFim?: string | null;
  totalItens: number;
  dtCriacao: string;
  cotacoesFixas: CotacaoFixa[];
}

// ----------------------------------------------------------------------------
// Roteiro (cidades)
// ----------------------------------------------------------------------------

export interface ViagemCidadeRequest {
  pais: string;
  cidade: string;
  dataInicio: string;
  dataFim: string;
  ordem: number;
  observacoes?: string | null;
  /** Onde vou ficar na cidade (base do "como chegar"). */
  endereco?: string | null;
}

export interface ViagemCidade extends ViagemCidadeRequest {
  id: string;
  /** O que fazer na cidade, já na ordem escolhida. */
  atividades?: ViagemCidadeAtividade[];
}

/** O que vou fazer na cidade. */
export interface ViagemCidadeAtividadeRequest {
  nome: string;
  /** 'yyyy-MM-dd' (opcional; dentro das datas da cidade). */
  data?: string | null;
  /** 'HH:mm:ss' (opcional). */
  horario?: string | null;
  endereco?: string | null;
}

export interface ViagemCidadeAtividade extends ViagemCidadeAtividadeRequest {
  id: string;
  viagemCidadeId: string;
  ordem: number;
}

/** Deslocamento do roteiro. Horários locais, sem fuso ('yyyy-MM-ddTHH:mm:ss'). */
export interface ViagemDeslocamentoRequest {
  tipoTransporteId: number;
  localSaida: string;
  localChegada: string;
  dataHoraSaida?: string | null;
  dataHoraChegada?: string | null;
  observacoes?: string | null;
}

export interface ViagemDeslocamento extends ViagemDeslocamentoRequest {
  id: string;
  tipoTransporteNome: string;
  /** Chegada menos saída; negativo indica fuso diferente. */
  duracaoMinutos?: number | null;
  ordem: number;
}

/** Uma posição do roteiro (cidades e deslocamentos dividem a mesma ordem). */
export interface RoteiroPosicao {
  tipo: 'cidade' | 'deslocamento';
  id: string;
}

// ----------------------------------------------------------------------------
// Itens
// ----------------------------------------------------------------------------

export interface ViagemItemTransporteRequest {
  tipoTransporteId: number;
  origem: string;
  destino: string;
  dataHoraSaida?: string | null;
  dataHoraChegada?: string | null;
  tempoViagemMinutos?: number | null;
}

export interface ViagemItemTransporte extends ViagemItemTransporteRequest {
  tipoTransporteNome: string;
}

export interface ViagemItemHospedagemRequest {
  nomeLocal: string;
  endereco?: string | null;
  linkReserva?: string | null;
  checkIn: string;
  checkOut: string;
}

export interface ViagemItemHospedagem extends ViagemItemHospedagemRequest {
  noites: number;
}

export interface ViagemItemRequest {
  viagemCidadeId?: string | null;
  viagemCategoriaId: number;
  descricao: string;
  valorOriginal: number;
  moedaId: number;
  observacoes?: string | null;
  link?: string | null;
  /** true = fora dos totais (opção descartada no planejamento). */
  desconsiderado?: boolean;
  transporte?: ViagemItemTransporteRequest | null;
  hospedagem?: ViagemItemHospedagemRequest | null;
}

export interface ViagemItem {
  id: string;
  viagemCidadeId?: string | null;
  cidadeNome?: string | null;
  categoriaId: number;
  categoriaNome: string;
  descricao: string;
  valorOriginal: number;
  moedaId: number;
  moedaCodigo: string;
  comprado: boolean;
  desconsiderado: boolean;
  dataCompra?: string | null;
  valorBrlCongelado?: number | null;
  /** Valor em BRL hoje: congelado se comprado, senão pela cotação atual. */
  valorBrlAtual?: number | null;
  /** Valor de hoje em cada moeda pedida (chave = código ISO). */
  valores: Record<string, number | null>;
  observacoes?: string | null;
  link?: string | null;
  /** Instruções de transporte público geradas por IA (só item comprado). */
  comoChegar?: string | null;
  comoChegarGeradoEm?: string | null;
  transporte?: ViagemItemTransporte | null;
  hospedagem?: ViagemItemHospedagem | null;
}

// ----------------------------------------------------------------------------
// Importação com IA (rascunhos para o usuário conferir)
// ----------------------------------------------------------------------------

/** Datas/horas em "yyyy-MM-ddTHH:mm" (hora local, formato do input datetime-local). */
export interface TransporteImportado {
  tipoTransporteId?: number | null;
  origem?: string | null;
  destino?: string | null;
  dataHoraSaida?: string | null;
  dataHoraChegada?: string | null;
  tempoViagemMinutos?: number | null;
}

export interface HospedagemImportada {
  nomeLocal?: string | null;
  endereco?: string | null;
  linkReserva?: string | null;
  checkIn?: string | null;
  checkOut?: string | null;
}

export interface CidadeSugerida {
  cidade: string;
  pais: string;
  dataInicio?: string | null;
  dataFim?: string | null;
  endereco?: string | null;
  ordem: number;
}

export interface ItemImportado {
  viagemCategoriaId?: number | null;
  descricao: string;
  valorOriginal?: number | null;
  moedaId?: number | null;
  link?: string | null;
  observacoes?: string | null;
  tipoDetalhe: 'nenhum' | 'transporte' | 'hospedagem';
  transporte?: TransporteImportado | null;
  hospedagem?: HospedagemImportada | null;
  viagemCidadeId?: string | null;
  cidadeSugerida?: CidadeSugerida | null;
  enderecoParaCidade?: string | null;
  avisos: string[];
}

export interface ImportacaoResultado {
  fonte: string;
  itens: ItemImportado[];
  avisos: string[];
}

// ----------------------------------------------------------------------------
// Resumo e comparativo
// ----------------------------------------------------------------------------

export interface ValorMultiMoeda {
  brl: number;
  convertidos: Record<string, number | null>;
}

export interface Valores {
  realizado: ValorMultiMoeda;
  pendente: ValorMultiMoeda;
  total: ValorMultiMoeda;
  itensSemCotacao: number;
}

export interface ResumoCategoria {
  id: number;
  nome: string;
  valores: Valores;
  /** Valor planejado em BRL (null = não definido). */
  planejado?: number | null;
}

export interface ResumoViagem {
  projetoId: string;
  nome: string;
  moedas: string[];
  categorias: ResumoCategoria[];
  totais: Valores;
  /** Soma dos planejados (null = nenhum). */
  planejadoTotal?: number | null;
}

export interface ComparativoProjeto {
  projetoId: string;
  nome: string;
  realizado?: number | null;
  pendente?: number | null;
  total?: number | null;
  itensSemCotacao: number;
}

export interface ComparativoCategoria {
  id: number;
  nome: string;
  /** Total da categoria por projeto (chave = projetoId). */
  totais: Record<string, number | null>;
}

export interface Comparativo {
  moeda: string;
  projetos: ComparativoProjeto[];
  categorias: ComparativoCategoria[];
}

// ----------------------------------------------------------------------------
// Auxiliares
// ----------------------------------------------------------------------------

/** Converte um Date (do datepicker) em 'yyyy-MM-dd', sem mexer no fuso. */
export function paraDataIso(data: Date | string | null | undefined): string | null {
  if (!data) return null;
  if (typeof data === 'string') return data.substring(0, 10);
  const mes = String(data.getMonth() + 1).padStart(2, '0');
  const dia = String(data.getDate()).padStart(2, '0');
  return `${data.getFullYear()}-${mes}-${dia}`;
}

/** Converte 'yyyy-MM-dd' em Date local (para o datepicker). */
export function deDataIso(valor: string | null | undefined): Date | null {
  if (!valor) return null;
  const [ano, mes, dia] = valor.substring(0, 10).split('-').map(Number);
  return new Date(ano, mes - 1, dia);
}

/** Valor de um <input type="datetime-local"> para ISO com fuso (DateTimeOffset). */
export function deDataHoraLocal(valor: string | null | undefined): string | null {
  return valor ? new Date(valor).toISOString() : null;
}

/** ISO (DateTimeOffset) para o formato do <input type="datetime-local">. */
export function paraDataHoraLocal(valor: string | null | undefined): string {
  if (!valor) return '';
  const d = new Date(valor);
  const p = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(d.getHours())}:${p(d.getMinutes())}`;
}

/** Mensagem de erro da API ({ message } ou { mensagem } ou ModelState). */
export function mensagemDeErro(err: any, padrao: string): string {
  const e = err?.error;
  if (!e) return padrao;
  if (typeof e === 'string') return e;
  if (e.message) return e.message;
  if (e.mensagem) return e.mensagem;
  if (e.errors) {
    return Object.values(e.errors as Record<string, string[] | string>)
      .flatMap((v) => (Array.isArray(v) ? v : [v]))
      .join(' ');
  }
  return e.title ?? padrao;
}
