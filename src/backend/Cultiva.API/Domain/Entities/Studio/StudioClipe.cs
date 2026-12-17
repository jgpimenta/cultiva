using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities.Studio;

/// <summary>Um arquivo de vídeo de uma gravação.</summary>
public class StudioClipe : BaseEntity
{
    public Guid GravacaoId { get; set; }
    public StudioGravacao Gravacao { get; set; } = null!;

    public string NomeArquivo { get; set; } = string.Empty;

    /// <summary>Relativo à pasta da gravação.</summary>
    public string CaminhoRelativo { get; set; } = string.Empty;

    /// <summary>Ordem de gravação (data de criação do arquivo, depois o nome).</summary>
    public int Ordem { get; set; }

    public decimal DuracaoSeg { get; set; }
    public int Largura { get; set; }
    public int Altura { get; set; }
    public decimal Fps { get; set; }
    public DateTime? DtGravacao { get; set; }

    public StudioClipeClassificacao Classificacao { get; set; } = StudioClipeClassificacao.Fala;

    /// <summary>% do tempo com voz (0–100).</summary>
    public decimal ProporcaoFala { get; set; }

    public byte? Nota { get; set; }
    public string? Observacao { get; set; }

    public bool Transcrito { get; set; }

    /// <summary>[{"t":"igreja","i":12.34,"f":12.71,"p":0.94}, ...]</summary>
    public string? PalavrasJson { get; set; }

    public ICollection<StudioTrecho> Trechos { get; set; } = new List<StudioTrecho>();
}
