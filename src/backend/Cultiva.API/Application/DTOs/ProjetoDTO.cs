using Cultiva.API.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Cultiva.API.Application.DTOs;

public class ProjetoRequestDTO
{
    [Required(ErrorMessage = "O título é obrigatório.")]
    [StringLength(200, ErrorMessage = "O título não pode exceder 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    [StringLength(50, ErrorMessage = "O número SALIC não pode exceder 50 caracteres.")]
    public string? NumeroSalic { get; set; }
    public string? Resumo { get; set; }
    public string? Modalidades { get; set; }
    public string? Objetivo { get; set; }
    public string? Justificativa { get; set; }
    public string? Metodologia { get; set; }
    [Required(ErrorMessage = "O segmento é obrigatório.")]
    public TipoSegmento? Segmento { get; set; }
    public ProjetoStatus? Status { get; set; }
    public TarefaPrioridade? Prioridade { get; set; }
    public DateTime? DtPrevistaInicio { get; set; }
    public DateTime? DtPrevistaFim { get; set; }
    public int? PublicoEstimado { get; set; }
    [Required(ErrorMessage = "O ID da empresa é obrigatório.")]
    public Guid EmpresaId { get; set; }
    [Required(ErrorMessage = "O ID do proprietário é obrigatório.")]
    public Guid UsuarioId { get; set; }
}

public class ProjetoResponseDTO
{
    public Guid Id { get; set; }
    public string? Titulo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public string? NumeroSalic { get; set; }
    public string? Resumo { get; set; }
    public string? Modalidades { get; set; }
    public string? Objetivo { get; set; }
    public string? Justificativa { get; set; }
    public string? Metodologia { get; set; }
    public TipoSegmento? Segmento { get; set; }
    public ProjetoStatus? Status { get; set; }
    public TarefaPrioridade? Prioridade { get; set; }
    public DateTime? DtPrevistaInicio { get; set; }
    public DateTime? DtPrevistaFim { get; set; }
    public DateTime? DtAprovacao { get; set; }
    public int? PublicoEstimado { get; set; }
    public string? ResumoIA { get; set; }
    public Guid EmpresaId { get; set; }
    public string? EmpresaNome { get; set; }
    public Guid? UsuarioId { get; set; }
    public string? ProprietarioNome { get; set; }
    public DateTime DtCriacao { get; set; }
    public DateTime? DtAtualizacao { get; set; }
    /// <summary>Função do usuário logado neste projeto (o front usa para mostrar ou esconder ações).</summary>
    public FuncaoNoProjeto? MinhaFuncao { get; set; }
    public ICollection<ProjetoUsuarioDTO>? UsuariosDoProjeto { get; set; }
    public ICollection<ProjetoHistoricoStatusDTO>? HistoricoDoStatus { get; set; }
}

public class ProjetoUsuarioDTO
{
    public Guid UsuarioId { get; set; }
    public string? UsuarioNome { get; set; }
    public string? UsuarioEmail { get; set; }
    public FuncaoNoProjeto Role { get; set; }
}

public class ProjetoHistoricoStatusDTO
{
    public ProjetoStatus DoStatus { get; set; }
    public ProjetoStatus ParaStatus { get; set; }
    public DateTime DtAlteracao { get; set; }
    public Guid UsuarioId { get; set; }
    public string? Observacoes { get; set; }
}

public class AlterarStatusProjetoDTO
{
    [Required(ErrorMessage = "O novo status é obrigatório.")]
    public ProjetoStatus NovoStatus { get; set; }
    public string? Observacao { get; set; }
}

public class AdicionarUsuarioProjetoDTO
{
    [Required(ErrorMessage = "O ID do usuário é obrigatório.")]
    public Guid UsuarioId { get; set; }
    public FuncaoNoProjeto Funcao { get; set; } // Opcional para remoção, obrigatório para adição
}

public class AdicionarUsuarioPorEmailDTO
{
    [Required(ErrorMessage = "O e-mail do usuário é obrigatório.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string Email { get; set; } = string.Empty;
    public FuncaoNoProjeto Funcao { get; set; } = FuncaoNoProjeto.Colaborador;
}

public class AdicionarDocumentoRequestDTO
{
    [Required(ErrorMessage = "O nome do arquivo é obrigatório.")]
    [StringLength(200, ErrorMessage = "O nome do arquivo não pode exceder 200 caracteres.")]
    public string NomeArquivo { get; set; } = string.Empty;

    [Required(ErrorMessage = "A URL do arquivo é obrigatória.")]
    [Url(ErrorMessage = "A URL do arquivo é inválida.")]
    public string UrlArquivo { get; set; } = string.Empty;

    [Required(ErrorMessage = "O tipo do documento é obrigatório.")]
    public TipoDocumento TipoDocumento { get; set; }
}

public class ProjetoDocumentoResponseDTO
{
    public Guid Id { get; set; }
    public Guid ProjetoId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string BlobUrl { get; set; } = string.Empty;
    public TipoDocumento Tipo { get; set; }
    public DateTime DtCriacao { get; set; }
}