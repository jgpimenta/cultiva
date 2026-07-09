using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class ProjetoHistoricoStatus : BaseEntity
{
    public Guid ProjetoId { get; set; }
    public ProjetoStatus? DoStatus { get; set; }
    public ProjetoStatus? ParaStatus { get; set; }
    public DateTime DtAlteracao { get; set; }
    public string? Observacoes { get; set; }
    public Guid UsuarioId { get; set; }

    // Navegação
    public Projeto Projeto { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
}