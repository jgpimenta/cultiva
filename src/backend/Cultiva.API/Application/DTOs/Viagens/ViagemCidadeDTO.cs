// =============================================================================
// ROTEIRO (CIDADES)
// =============================================================================

namespace Cultiva.API.Application.DTOs.Viagens;

using System.ComponentModel.DataAnnotations;

public class ViagemCidadeRequestDTO
{
    [Required(ErrorMessage = "O país é obrigatório.")]
    [StringLength(100)]
    public string Pais { get; set; } = string.Empty;

    [Required(ErrorMessage = "A cidade é obrigatória.")]
    [StringLength(150)]
    public string Cidade { get; set; } = string.Empty;

    [Required(ErrorMessage = "A data de início é obrigatória.")]
    public DateOnly DataInicio { get; set; }

    [Required(ErrorMessage = "A data de fim é obrigatória.")]
    public DateOnly DataFim { get; set; }

    public int Ordem { get; set; }

    [StringLength(1000)]
    public string? Observacoes { get; set; }

    /// <summary>Endereço onde vou ficar na cidade (usado no "como chegar").</summary>
    [StringLength(400)]
    public string? Endereco { get; set; }
}

public class ViagemCidadeResponseDTO
{
    public Guid Id { get; set; }
    public string Pais { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public DateOnly DataInicio { get; set; }
    public DateOnly DataFim { get; set; }
    public int Ordem { get; set; }
    public string? Observacoes { get; set; }
    public string? Endereco { get; set; }
    public List<ViagemCidadeAtividadeResponseDTO> Atividades { get; set; } = new();
}

// =============================================================================
// O QUE FAZER NA CIDADE
// =============================================================================

public class ViagemCidadeAtividadeRequestDTO
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(200)]
    public string Nome { get; set; } = string.Empty;

    public DateOnly? Data { get; set; }

    /// <summary>Horário local, "HH:mm".</summary>
    public TimeOnly? Horario { get; set; }

    [StringLength(400)]
    public string? Endereco { get; set; }
}

public class ViagemCidadeAtividadeResponseDTO
{
    public Guid Id { get; set; }
    public Guid ViagemCidadeId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public DateOnly? Data { get; set; }
    public TimeOnly? Horario { get; set; }
    public string? Endereco { get; set; }
    public int Ordem { get; set; }
}

// =============================================================================
// DESLOCAMENTOS DO ROTEIRO
// =============================================================================

public class ViagemDeslocamentoRequestDTO
{
    [Required(ErrorMessage = "O tipo de deslocamento é obrigatório.")]
    public int TipoTransporteId { get; set; }

    [Required(ErrorMessage = "O local de saída é obrigatório.")]
    [StringLength(300)]
    public string LocalSaida { get; set; } = string.Empty;

    [Required(ErrorMessage = "O local de chegada é obrigatório.")]
    [StringLength(300)]
    public string LocalChegada { get; set; } = string.Empty;

    /// <summary>Horário local, sem fuso ("yyyy-MM-ddTHH:mm").</summary>
    public DateTime? DataHoraSaida { get; set; }
    public DateTime? DataHoraChegada { get; set; }

    [StringLength(1000)]
    public string? Observacoes { get; set; }
}

public class ViagemDeslocamentoResponseDTO
{
    public Guid Id { get; set; }
    public int TipoTransporteId { get; set; }
    public string TipoTransporteNome { get; set; } = string.Empty;
    public string LocalSaida { get; set; } = string.Empty;
    public string LocalChegada { get; set; } = string.Empty;
    public DateTime? DataHoraSaida { get; set; }
    public DateTime? DataHoraChegada { get; set; }

    /// <summary>Chegada menos saída (horários locais). Null sem os dois horários.</summary>
    public int? DuracaoMinutos { get; set; }
    public int Ordem { get; set; }
    public string? Observacoes { get; set; }
}

// =============================================================================
// ORDEM
// =============================================================================

/// <summary>Uma posição do roteiro: "cidade" ou "deslocamento".</summary>
public class RoteiroPosicaoDTO
{
    [Required]
    public string Tipo { get; set; } = string.Empty;

    [Required]
    public Guid Id { get; set; }
}