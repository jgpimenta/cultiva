// =============================================================================
// PROJETO
// =============================================================================

using System.ComponentModel.DataAnnotations;

namespace Cultiva.API.Application.DTOs.Viagens;

public class ViagemProjetoRequestDTO
{
    [Required(ErrorMessage = "O nome do projeto é obrigatório.")]
    [StringLength(150, ErrorMessage = "O nome não pode exceder 150 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    public DateOnly? DataInicio { get; set; }
    public DateOnly? DataFim { get; set; }

    /// <summary>
    /// Taxas fixas por moeda, para viagens que já aconteceram. Null ou vazio = usa as cotações atuais.
    /// Ao atualizar, a lista enviada substitui a anterior.
    /// </summary>
    public List<ViagemCotacaoFixaDTO>? CotacoesFixas { get; set; }
}

public class ViagemCotacaoFixaDTO
{
    public int MoedaId { get; set; }

    /// <summary>Preenchido na resposta.</summary>
    public string? Codigo { get; set; }

    /// <summary>Quanto vale 1 unidade da moeda em BRL nesta viagem.</summary>
    public decimal Taxa { get; set; }
}

public class ViagemProjetoResponseDTO
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public DateOnly? DataInicio { get; set; }
    public DateOnly? DataFim { get; set; }
    public int TotalItens { get; set; }
    public DateTime DtCriacao { get; set; }
    public List<ViagemCotacaoFixaDTO> CotacoesFixas { get; set; } = new();
}
