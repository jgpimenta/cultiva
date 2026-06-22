using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class ProjectTask : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TarefaStatus Status { get; set; } = TarefaStatus.Criado;
    public TarefaPrioridade Priority { get; set; } = TarefaPrioridade.Media;
    public DateTime? DueDate { get; set; }
    public int? EstimatedHours { get; set; }
    public bool WasAiGenerated { get; set; } = false;
    public Guid ProjectId { get; set; }
    public Guid? AssigneeId { get; set; }
    public Guid? ParentTaskId { get; set; }    // para subtarefas

    // Navegação
    public Project Project { get; set; } = null!;
    public Usuario? Assignee { get; set; }
    public ProjectTask? ParentTask { get; set; }
    public ICollection<ProjectTask> SubTasks { get; set; } = new List<ProjectTask>();
}
