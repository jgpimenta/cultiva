using System.ComponentModel;

namespace Cultiva.API.Domain.Enums;

public enum TipoUsuario
{
    Administrador = 1,
    Gestor = 2,
    Produtor = 3,
    Colaborador = 4,
    Visualizador = 5
}

public enum FuncaoNoProjeto
{
    [Description("Proprietário")] Proprietario = 1,
    Gestor = 2,
    Colaborador = 3,
    Visualizador = 4
}

public enum ProjetoStatus
{
    [Description("Incluído")] Incluido = 1,
    [Description("Em Avaliação")] EmAvaliacao = 2,
    Aprovado = 3,
    [Description("Em Andamento")] EmAndamento = 4,
    [Description("Prestação de Contas")] PrestacaoContas = 5,
    [Description("Concluído")] Concluido = 6,
    Cancelado = 7
}

public enum TipoEvento
{
    Ensaio = 1,
    [Description("Gravação")] Gravacao = 2,
    [Description("Apresentação")] Apresentacao = 3,
    [Description("Exposição")] Exposicao = 4,
    Oficina = 5,
    [Description("Reunião")] Reuniao = 6,
    [Description("Coletiva de Imprensa")] ColetivaImprensa = 7,
    Prazo = 8,
    Outro = 99
}

public enum TipoSegmento
{
    [Description("Música")] Musica = 1,
    Audiovisual = 2,
    [Description("Artes Visuais")] ArtesVisuais = 3,
    Literatura = 4,
    [Description("Patrimônio Cultural")] PatrimonioCultural = 5,
    Circo = 6,
    [Description("Dança")] Danca = 7,
    Teatro = 8,
    Esporte = 9,
    Outro = 99
}

public enum TarefaStatus
{
    Criado = 1,
    [Description("Em Andamento")] EmAndamento = 2,
    Bloqueado = 3,
    [Description("Concluído")] Concluido = 4,
    Cancelado = 5
}

public enum TarefaPrioridade
{
    Baixa = 1,
    [Description("Média")] Media = 2,
    Alta = 3,
    [Description("Crítica")] Critica = 4
}

public enum TipoDocumento
{
    [Description("Plano de Trabalho")] PlanoTrabalho = 1,
    [Description("Orçamento")] Orcamento = 2,
    Contrato = 3,
    [Description("Prestação de Contas")] PrestacaoContas = 4,
    [Description("Material de Divulgação")] MaterialDivulgacao = 5,
    Outro = 99
}

public enum TipoEmpresa
{
    Cultural = 1,
    Esportiva = 2,
    Audiovisual = 3,
    Outra = 99
}

public enum ResponsabilidadeUsuario
{
    [Description("Técnico")] Tecnico = 1,
    [Description("Artístico")] Artistico = 2,
    Gerencial = 3,
    Outro = 99
}

public enum Genero
{
    Feminino = 1,
    Masculino = 2,
    [Description("Não Binário")] NaoBinario = 3,
    [Description("Não Informado")] NaoInformado = 4,
    Outro = 99
}

/// <summary>
/// Módulo Redes Sociais - Enumeração das redes sociais suportadas pelo sistema.
/// </summary>
public enum RedeSocial
{
    YouTube = 1,
    Instagram = 2,
    X = 3,
    TikTok = 4,
    Facebook = 5,
    LinkedIn = 6,
    Outro = 99
}
public enum FormatoPostagem
{
    [Description("Vídeo")] Video = 1,
    Reels = 2,
    Carrosel = 3,
    Story = 4,
    Shorts = 5,
    Live = 6,
    Foto = 7,
    Outro = 99
}
public enum StatusPostagem
{
    Ideia = 1,
    Planejado = 2,
    [Description("Em Produção")] EmProducao = 3,
    [Description("Aguardando Aprovação")] AguardandoAprovacao = 4,
    Aprovado = 5,
    Agendado = 6,
    Publicado = 7,
    Cancelado = 8
}

public enum ObjetivoPostagem
{
    [Description("Informativo")] Informativo = 1,
    [Description("Informativo")] Curiosidade = 2,
    [Description("Artístico")] Artistico = 3,
    [Description("Institucional")] Institucional = 4,
    [Description("Educativo")] Educacional = 5,
    [Description("Promocional")] Promocional = 6,
    [Description("Entretenimento")] Entretenimento = 7,
    [Description("Engajamento")] Engajamento = 8,
    [Description("Notícia")] Noticia = 9,
    [Description("Evento")] Evento = 10,
    Outro = 99
}