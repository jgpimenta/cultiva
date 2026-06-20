using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class Project : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public SegmentoCultural Segment { get; set; }
    public ProjetoStatus Status { get; set; } = ProjetoStatus.Incluido;
    public decimal? TotalBudget { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? TargetLocation { get; set; }
    public int? EstimatedAudience { get; set; }
    public string? FundingSource { get; set; }   // ex: Lei Rouanet, Proac, Edital X
    public string? AiSummary { get; set; }        // resumo gerado pela IA
    public Guid OrganizationId { get; set; }
    public Guid OwnerId { get; set; }

    // Navegação
    public Organization Organization { get; set; } = null!;
    public User Owner { get; set; } = null!;
    public ICollection<ProjectMember> Members { get; set; } = new List<ProjectMember>();
    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
    public ICollection<ProjectDocument> Documents { get; set; } = new List<ProjectDocument>();
    public ICollection<ProjectEvent> Events { get; set; } = new List<ProjectEvent>();
    public ICollection<ProjectStatusHistory> StatusHistory { get; set; } = new List<ProjectStatusHistory>();
}
