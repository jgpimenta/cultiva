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
    Proprietario = 1,
    Gestor = 2,
    Colaborador = 3,
    Visualizador = 4
}

public enum ProjetoStatus
{
    Incluido = 1,
    EmAvaliacao = 2,
    Aprovado = 3,
    EmAndamento = 4,
    PrestacaoContas = 5,
    Concluido = 6,
    Cancelado = 7
}

public enum TipoEvento
{
    Ensaio = 1,
    Gravacao = 2,
    Apresentacao = 3,
    Exposicao = 4,
    Oficina = 5,
    Reuniao = 6,
    ColetivaImprensa = 7,
    Prazo = 8,
    Outro = 99
}

public enum Segmento
{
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

public enum TarefaStatus
{
    Criado = 1,
    EmAndamento = 2,
    Bloqueado = 3,
    Concluido = 4,
    Cancelado = 5
}

public enum TarefaPrioridade
{
    Baixa = 1,
    Media = 2,
    Alta = 3,
    Critica = 4
}

public enum TipoDocumento
{
    PlanoTrabalho = 1,
    Orcamento = 2,
    Contrato = 3,
    PrestacaoContas = 4,
    MaterialDivulgacao = 5,
    Outro = 99
}

public enum TipoEmpresa
{
    Cultural = 1,
    Esportiva = 2,
    Outra = 99
}

public enum ResponsabilidadeUsuario
{
    Tecnico = 1,
    Artisitico = 2,
    Gerencial = 3,
    Outro = 99
}

public enum Genero
{
    Feminino = 1,
    Masculino = 2,
    NaoBinario = 3,
    PrefiroNaoInformar = 4,
    Outro = 99
}