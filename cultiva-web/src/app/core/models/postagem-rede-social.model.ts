export enum RedeSocial {
    YouTube = 1,
    Instagram = 2,
    X = 3,
    TikTok = 4,
    Facebook = 5,
    LinkedIn = 6,
    Outro = 99
}

export enum FormatoPostagem {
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
    EmProducao = 3,
    AguardandoAprovacao = 4,
    Aprovado = 5,
    Agendado = 6,
    Publicado = 7,
    Cancelado = 8
}

export enum ObjetivoPostagem
{
    Informativo = 1,
    Curiosidade = 2,
    Artistico = 3,
    Institucional = 4,
    Educacional = 5,
    Promocional = 6,
    Entretenimento = 7,
    Engajamento = 8,
    Noticia = 9,
    Evento = 10,
    Outro = 99
}

export interface PostagemRedeSocial {
  id: string;
  projetoId: string;
  projetoTitulo?: string;
  redeSocial: RedeSocial;
  dtPublicacao?: string;
  formatoDaPostagem: FormatoPostagem;
  titulo: string;
  temaPauta?: string;
  cta?: string;
  objetivoDaPostagem: ObjetivoPostagem
  status: StatusPostagem;
  link?: string;
  legenda?: string;
  dtCriacao: string;
  dtAtualizacao?: string;
}

export interface PostagemRedeSocialRequest {
  projetoId: string;
  redeSocial: RedeSocial;
  dtPublicacao?: string;
  formatoDaPostagem: FormatoPostagem;
  titulo: string;
  temaPauta?: string;
  cta: string;
  objetivoDaPostagem: ObjetivoPostagem;
  status?: StatusPostagem;
  link?: string;
  legenda?: string;
}