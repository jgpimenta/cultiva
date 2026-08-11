export enum RedeSocial {
    YouTube = 1,
    Instagram = 2,
    X = 3,
    TikTok = 4,
    Facebook = 5,
    LinkedIn = 6,
    Outro = 99
}

export enum TipoConteudoPostagem {
    Video = 1,
    Reels = 2,
    Carrosel = 3,
    Story = 4,
    Shorts = 5,
    Live = 6,
    Foto = 7,
    Outro = 99
}

export enum StatusPostagem {
    Ideia = 1,
    Planejado = 2,
    Criando = 3,
    Agendado = 4,
    Publicado = 5,
    Cancelado = 6
}

export interface PostagemRedeSocial {
  id: string;
  projetoId: string;
  projetoTitulo?: string;
  redeSocial: RedeSocial;
  dtPublicacao: string;
  tipoConteudo: TipoConteudoPostagem;
  titulo: string;
  descricao?: string;
  status: StatusPostagem;
  dtCriacao: string;
  dtAtualizacao?: string;
}

export interface PostagemRedeSocialRequest {
  projetoId: string;
  redeSocial: RedeSocial;
  dtPublicacao: string;
  tipoConteudo: TipoConteudoPostagem;
  titulo: string;
  descricao?: string;
  status?: StatusPostagem;
}