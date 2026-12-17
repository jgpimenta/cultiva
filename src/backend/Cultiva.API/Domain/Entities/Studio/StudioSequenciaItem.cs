using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities.Studio;

/// <summary>Um trecho de clipe na montagem de um vídeo, com os cortes internos.</summary>
public class StudioSequenciaItem : BaseEntity
{
    public Guid VideoId { get; set; }
    public StudioVideo Video { get; set; } = null!;

    public Guid ClipeId { get; set; }
    public StudioClipe Clipe { get; set; } = null!;

    public int Ordem { get; set; }

    /// <summary>Janela do clipe usada (s).</summary>
    public decimal Inicio { get; set; }
    public decimal Fim { get; set; }

    /// <summary>[[13.10,14.02],[20.5,21.0]]: intervalos removidos dentro da janela.</summary>
    public string? CortesJson { get; set; }

    public StudioPapel Papel { get; set; } = StudioPapel.Corpo;

    /// <summary>Shorts: centro horizontal do corte 9:16 (0 = esquerda, 1 = direita).</summary>
    public decimal? EnquadramentoX { get; set; }

    public string? Rotulo { get; set; }
}
