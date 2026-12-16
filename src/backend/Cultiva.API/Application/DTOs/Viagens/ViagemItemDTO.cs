
namespace Cultiva.API.Application.DTOs.Viagens;

using System.ComponentModel.DataAnnotations;

public class ViagemItemRequestDTO
{
    public Guid? ViagemCidadeId { get; set; }

    [Required(ErrorMessage = "A categoria é obrigatória.")]
    public int ViagemCategoriaId { get; set; }

    [Required(ErrorMessage = "A descrição é obrigatória.")]
    [StringLength(300)]
    public string Descricao { get; set; } = string.Empty;

    [Required(ErrorMessage = "O valor é obrigatório.")]
    public decimal ValorOriginal { get; set; }

    [Required(ErrorMessage = "A moeda é obrigatória.")]
    public int MoedaId { get; set; }

    [StringLength(1000)]
    public string? Observacoes { get; set; }

    [StringLength(2048)]
    public string? Link { get; set; }

    /// <summary>true = fora dos totais (opção descartada). Não vale para item comprado.</summary>
    public bool Desconsiderado { get; set; }

    /// <summary>Preencher somente para itens de transporte.</summary>
    public ViagemItemTransporteRequestDTO? Transporte { get; set; }

    /// <summary>Preencher somente para itens de hospedagem.</summary>
    public ViagemItemHospedagemRequestDTO? Hospedagem { get; set; }
}

public class ViagemItemResponseDTO
{
    public Guid Id { get; set; }
    public Guid? ViagemCidadeId { get; set; }
    public string? CidadeNome { get; set; }
    public int CategoriaId { get; set; }
    public string CategoriaNome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public decimal ValorOriginal { get; set; }
    public int MoedaId { get; set; }
    public string MoedaCodigo { get; set; } = string.Empty;

    public bool Comprado { get; set; }
    public bool Desconsiderado { get; set; }
    public DateTimeOffset? DataCompra { get; set; }
    public decimal? ValorBrlCongelado { get; set; }

    /// <summary>Valor em BRL hoje: congelado se comprado, senão pela cotação atual.</summary>
    public decimal? ValorBrlAtual { get; set; }

    /// <summary>Valor de hoje convertido para cada moeda solicitada (chave = código ISO).</summary>
    public Dictionary<string, decimal?> Valores { get; set; } = new();

    public string? Observacoes { get; set; }
    public string? Link { get; set; }

    /// <summary>Instruções de transporte público (IA), geradas depois da compra.</summary>
    public string? ComoChegar { get; set; }
    public DateTimeOffset? ComoChegarGeradoEm { get; set; }

    public ViagemItemTransporteResponseDTO? Transporte { get; set; }
    public ViagemItemHospedagemResponseDTO? Hospedagem { get; set; }
}

public class ConsiderarItemRequestDTO
{
    /// <summary>true = conta nos totais; false = desconsiderado.</summary>
    public bool Considerar { get; set; }
}

public class ComprarItemRequestDTO
{
    /// <summary>Opcional. Se não informado, usa a data e hora atual.</summary>
    public DateTimeOffset? DataCompra { get; set; }
}
