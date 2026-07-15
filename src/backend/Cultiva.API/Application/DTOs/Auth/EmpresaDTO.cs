using Cultiva.API.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Cultiva.API.Application.DTOs.Empresa;

// =============================================================================
// REQUEST DTOs — dados recebidos nas requisições HTTP
// =============================================================================

/// <summary>
/// DTO utilizado para criar uma empresa. (tem campos obrigatórios)
/// Os campos obrigatórios são validados via DataAnnotations.
/// </summary>
public class EmpresaRequestDTO
{
    [Required(ErrorMessage = "A razão social é obrigatória.")]
    [MaxLength(200, ErrorMessage = "A razão social deve ter no máximo 200 caracteres.")]
    public string RazaoSocial { get; set; } = string.Empty;

    [Required(ErrorMessage = "O nome fantasia é obrigatório.")]
    [MaxLength(200, ErrorMessage = "O nome fantasia deve ter no máximo 200 caracteres.")]
    public string NomeFantasia { get; set; } = string.Empty;

    [Required(ErrorMessage = "O CNPJ é obrigatório.")]
    [StringLength(14, MinimumLength = 14, ErrorMessage = "O CNPJ deve conter exatamente 14 dígitos.")]
    public string CNPJ { get; set; } = string.Empty;

    [Required(ErrorMessage = "O tipo de empresa é obrigatório.")]
    public TipoEmpresa TipoEmpresa { get; set; }

    [MaxLength(20)]
    public string? TelefoneComercial { get; set; }

    [MaxLength(20)]
    public string? Whatsapp { get; set; }

    [MaxLength(30)]
    public string? InscricaoEstadual { get; set; }

    public DateTime? DtConstituicao { get; set; }

    public string? Observacao { get; set; }

    [EmailAddress(ErrorMessage = "O e-mail informado não é válido.")]
    [MaxLength(150)]
    public string? Email { get; set; }

    [MaxLength(200)]
    public string? Site { get; set; }

    [MaxLength(100)]
    public string? Instagram { get; set; }

    [MaxLength(100)]
    public string? Facebook { get; set; }

    [MaxLength(100)]
    public string? Linkedin { get; set; }

    [MaxLength(100)]
    public string? TikTok { get; set; }
}

/// <summary>
/// DTO utilizado atualizar uma empresa. (não tem campos obrigatórios)
/// Os campos obrigatórios são validados via DataAnnotations.
/// </summary>
public class EmpresaRequestAtualizarDTO
{
    [MaxLength(200, ErrorMessage = "A razão social deve ter no máximo 200 caracteres.")]
    public string RazaoSocial { get; set; } = string.Empty;

    [MaxLength(200, ErrorMessage = "O nome fantasia deve ter no máximo 200 caracteres.")]
    public string NomeFantasia { get; set; } = string.Empty;

    [StringLength(14, MinimumLength = 14, ErrorMessage = "O CNPJ deve conter exatamente 14 dígitos.")]
    public string CNPJ { get; set; } = string.Empty;

    public TipoEmpresa TipoEmpresa { get; set; }

    [MaxLength(20)]
    public string? TelefoneComercial { get; set; }

    [MaxLength(20)]
    public string? Whatsapp { get; set; }

    [MaxLength(30)]
    public string? InscricaoEstadual { get; set; }

    public DateTime? DtConstituicao { get; set; }

    public string? Observacao { get; set; }

    [EmailAddress(ErrorMessage = "O e-mail informado não é válido.")]
    [MaxLength(150)]
    public string? Email { get; set; }

    [MaxLength(200)]
    public string? Site { get; set; }

    [MaxLength(100)]
    public string? Instagram { get; set; }

    [MaxLength(100)]
    public string? Facebook { get; set; }

    [MaxLength(100)]
    public string? Linkedin { get; set; }

    [MaxLength(100)]
    public string? TikTok { get; set; }
}

// =============================================================================
// RESPONSE DTOs — dados retornados nas respostas HTTP
// =============================================================================

/// <summary>
/// DTO completo retornado nas respostas da API.
/// Expõe todos os dados públicos de uma empresa, incluindo contagens de relacionamentos.
/// </summary>
public class EmpresaResponseDTO
{
    public Guid Id { get; set; }
    public string RazaoSocial { get; set; } = string.Empty;
    public string NomeFantasia { get; set; } = string.Empty;
    public string? CNPJ { get; set; }
    public TipoEmpresa TipoEmpresa { get; set; }
    public string? TelefoneComercial { get; set; }
    public string? Whatsapp { get; set; }
    public string? InscricaoEstadual { get; set; }
    public DateTime? DtConstituicao { get; set; }
    public string? Observacao { get; set; }
    public string? Email { get; set; }
    public string? Site { get; set; }
    public string? Instagram { get; set; }
    public string? Facebook { get; set; }
    public string? Linkedin { get; set; }
    public string? TikTok { get; set; }
    public bool Ativo { get; set; }
    public DateTime DtCriacao { get; set; }
    public DateTime? DtAtualizacao { get; set; }
    public int TotalUsuarios { get; set; }
    public int TotalProjetos { get; set; }
}

/// <summary>
/// DTO resumido da empresa, utilizado em listagens ou como referência em outros DTOs.
/// Evita trafegar dados desnecessários quando apenas a identificação é necessária.
/// </summary>
public class EmpresaResumoDTO
{
    public Guid Id { get; set; }
    public string RazaoSocial { get; set; } = string.Empty;
    public string NomeFantasia { get; set; } = string.Empty;
    public string? CNPJ { get; set; }
    public TipoEmpresa TipoEmpresa { get; set; }
    public bool Ativo { get; set; }
}