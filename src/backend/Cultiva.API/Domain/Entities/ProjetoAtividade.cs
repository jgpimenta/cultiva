using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class ProjetoAtividade : BaseEntity
{
    public string Titulo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public TarefaStatus Status { get; set; } = TarefaStatus.Criado;
    public TarefaPrioridade Prioridade { get; set; } = TarefaPrioridade.Media;
    public DateTime? DtVencimento { get; set; }
    public int? HorasEstimadas { get; set; }
    public bool WasAiGenerated { get; set; } = false;
    public Guid ProjetoId { get; set; }
    public Guid? ResponsavelId { get; set; }
    public Guid? AtividadeFilhoId { get; set; }    // para subatividades

    // Navegação
    public Projeto Projeto { get; set; } = null!;
    public Usuario? Responsavel { get; set; }
    public ProjetoAtividade? AtividadeFilho { get; set; }
    public ICollection<ProjetoAtividade> AtividadesFilhos { get; set; } = new List<ProjetoAtividade>();
}
