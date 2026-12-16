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
