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

/** Função de um usuário dentro de um projeto (igual ao enum FuncaoNoProjeto da API). */
export enum FuncaoNoProjeto {
  Proprietario = 1,
  Gestor = 2,
  Colaborador = 3,
  Visualizador = 4
}

export const NOMES_FUNCAO: Record<FuncaoNoProjeto, string> = {
  [FuncaoNoProjeto.Proprietario]: 'Proprietário',
  [FuncaoNoProjeto.Gestor]: 'Gestor',
  [FuncaoNoProjeto.Colaborador]: 'Colaborador',
  [FuncaoNoProjeto.Visualizador]: 'Visualizador'
};

// O que cada função pode fazer (mesmas regras do AcessoProjetoService da API;
// a API é quem garante, aqui é só para mostrar ou esconder botões).
export const podeEditarProjeto = (f?: FuncaoNoProjeto | null) =>
  f === FuncaoNoProjeto.Proprietario || f === FuncaoNoProjeto.Gestor;
export const podeGerenciarEquipe = podeEditarProjeto;
export const podeExcluirProjeto = (f?: FuncaoNoProjeto | null) => f === FuncaoNoProjeto.Proprietario;
export const podeEditarPostagens = (f?: FuncaoNoProjeto | null) =>
  f === FuncaoNoProjeto.Proprietario || f === FuncaoNoProjeto.Gestor || f === FuncaoNoProjeto.Colaborador;
export const podeExcluirPostagens = podeEditarProjeto;

export interface ProjetoUsuario {
  usuarioId: string;
  usuarioNome?: string;
  usuarioEmail?: string;
  role: FuncaoNoProjeto;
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
  /** Função do usuário logado neste projeto. */
  minhaFuncao?: FuncaoNoProjeto | null;
  usuariosDoProjeto?: ProjetoUsuario[];
  historicoDoStatus?: ProjetoHistoricoStatus[];
}