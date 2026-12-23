using System.ComponentModel;

namespace Cultiva.API.Domain.Enums;

/// <summary>Colunas do quadro do Studio.</summary>
public enum StudioFase
{
    Planejamento = 1,
    [Description("Produção")] Producao = 2,
    Thumbnail = 3,
    [Description("Publicação")] Publicacao = 4,
    [Description("Pós-publicação")] PosPublicacao = 5
}

/// <summary>Etapas prontas do workflow. As criadas pelo usuário são Personalizada.</summary>
public enum StudioEtapaTipo
{
    Ideia = 1,
    Roteiro = 2,
    [Description("Gravação")] Gravacao = 3,
    [Description("Edição")] Edicao = 4,
    [Description("Transcrição do áudio")] Transcricao = 5,
    [Description("Fotos base da thumb")] ThumbFotos = 6,
    [Description("Conceito da thumb")] ThumbConceito = 7,
    [Description("Gerar as thumbs")] ThumbGeracao = 8,
    [Description("Texto das thumbs")] ThumbTexto = 9,
    [Description("Exportar as thumbs")] ThumbExportar = 10,
    [Description("Título e descrição")] Metadados = 11,
    [Description("Publicar o vídeo")] Publicar = 12,
    Shorts = 13,
    [Description("Divulgação")] Divulgacao = 14,
    Resultados = 15,
    Personalizada = 99
}

public enum StudioEtapaStatus
{
    Pendente = 1,
    [Description("Em andamento")] EmAndamento = 2,
    [Description("Concluída")] Concluida = 3,
    [Description("Não se aplica")] Pulada = 4
}

public enum StudioTranscricaoStatus
{
    [Description("Na fila")] Pendente = 1,
    Transcrevendo = 2,
    Pronta = 3,
    Erro = 4,
    Cancelada = 5
}

/// <summary>Os números 1 a 4 eram do Studio antigo (importar, transcrever clipes, exportar, limpar).</summary>
public enum StudioTarefaTipo
{
    [Description("Transcrever áudio")] TranscreverAudio = 5
}

public enum StudioTarefaStatus
{
    Pendente = 1,
    [Description("Em execução")] EmExecucao = 2,
    [Description("Concluída")] Concluida = 3,
    Erro = 4,
    Cancelada = 5
}
