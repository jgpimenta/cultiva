using System.ComponentModel;

namespace Cultiva.API.Domain.Enums;

/// <summary>O que a ideia deve render: vídeo longo, shorts ou os dois.</summary>
public enum StudioFormato
{
    Longo = 1,
    Short = 2,
    [Description("Longo e shorts")] LongoEShorts = 3
}

public enum StudioIdeiaStatus
{
    Ideia = 1,
    Aprovada = 2,
    [Description("Em produção")] EmProducao = 3,
    Publicada = 4,
    Arquivada = 5
}

public enum StudioVideoTipo
{
    Longo = 1,
    Short = 2
}

public enum StudioVideoStatus
{
    Planejamento = 1,
    Gravado = 2,
    Decupagem = 3,
    Exportado = 4,
    Publicado = 5
}

public enum StudioProporcao
{
    [Description("Horizontal 16:9")] Horizontal16x9 = 1,
    [Description("Vertical 9:16")] Vertical9x16 = 2
}

public enum StudioGravacaoStatus
{
    Pendente = 1,
    Importando = 2,
    Transcrevendo = 3,
    Pronta = 4,
    Erro = 5
}

public enum StudioClipeClassificacao
{
    [Description("Com fala")] Fala = 1,
    [Description("Sem fala")] SemFala = 2,
    Descartado = 3
}

public enum StudioPapel
{
    Hook = 1,
    Corpo = 2,
    [Description("Transição")] Transicao = 3,
    [Description("Finalização")] Finalizacao = 4
}

public enum StudioTarefaTipo
{
    Importar = 1,
    Transcrever = 2,
    Exportar = 3,
    Limpar = 4
}

public enum StudioTarefaStatus
{
    Pendente = 1,
    [Description("Em execução")] EmExecucao = 2,
    [Description("Concluída")] Concluida = 3,
    Erro = 4,
    Cancelada = 5
}
