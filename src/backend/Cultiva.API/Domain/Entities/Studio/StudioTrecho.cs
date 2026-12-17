namespace Cultiva.API.Domain.Entities.Studio;

/// <summary>Uma frase da transcrição. Base da detecção de repetições e da sugestão de shorts.</summary>
public class StudioTrecho : BaseEntity
{
    public Guid ClipeId { get; set; }
    public StudioClipe Clipe { get; set; } = null!;

    public int Ordem { get; set; }
    public decimal Inicio { get; set; }
    public decimal Fim { get; set; }
    public string Texto { get; set; } = string.Empty;

    /// <summary>Trechos com o mesmo número são tentativas da mesma fala.</summary>
    public int? GrupoRepeticao { get; set; }
    public bool MelhorDoGrupo { get; set; }
}
