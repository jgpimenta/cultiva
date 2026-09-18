export enum TipoSegmento {
  Musica = 1,
  Audiovisual = 2,
  ArtesVisuais = 3,
  Literatura = 4,
  PatrimonioCultural = 5,
  Circo = 6,
  Danca = 7,
  Teatro = 8,
  Esporte = 9,
  Outro = 99
}

export enum ProjetoStatus {
  Incluido = 1,
  EmAvaliacao = 2,
  Aprovado = 3,
  EmAndamento = 4,
  PrestacaoContas = 5,
  Concluido = 6,
  Cancelado = 7
}

export enum TarefaPrioridade {
  Baixa = 1,
  Media = 2,
  Alta = 3,
  Critica = 4
}

export interface ProjetoUsuario {
  usuarioId: string;
  usuarioNome?: string;
  role: string;
}

export interface ProjetoHistoricoStatus {
  doStatus: ProjetoStatus;
  paraStatus: ProjetoStatus;
  dtAlteracao: string;
  usuarioId: string;
  observacoes?: string;
}

export interface ProjetoRequest {
  titulo: string;
  descricao?: string;
  numeroSalic?: string;
  resumo?: string;
  modalidades?: string;
  objetivo?: string;
  justificativa?: string;
  metodologia?: string;
  segmento: TipoSegmento;
  status?: ProjetoStatus;
  prioridade?: TarefaPrioridade;
  dtPrevistaInicio?: string;
  dtPrevistaFim?: string;
  publicoEstimado?: number;
  empresaId?: string;
  usuarioId: string;
}

export interface Projeto {
  id: string;
  titulo: string;
  descricao?: string;
  numeroSalic?: string;
  resumo?: string;
  modalidades?: string;
  objetivo?: string;
  justificativa?: string;
  metodologia?: string;
  segmento: TipoSegmento;
  status: ProjetoStatus;
  prioridade: TarefaPrioridade;
  dtPrevistaInicio?: string;
  dtPrevistaFim?: string;
  dtAprovacao?: string;
  publicoEstimado?: number;
  resumoIA?: string;
  empresaId?: string;
  empresaNome?: string;
  usuarioId: string;
  proprietarioNome?: string;
  dtCriacao: string;
  dtAtualizacao?: string;
  usuariosDoProjeto?: ProjetoUsuario[];
  historicoDoStatus?: ProjetoHistoricoStatus[];
}