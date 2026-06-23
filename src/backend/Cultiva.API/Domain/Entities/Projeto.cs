using Cultiva.API.Domain.Enums;
using MediatR.NotificationPublishers;

namespace Cultiva.API.Domain.Entities;

public class Projeto : BaseEntity
{
    public string Titulo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public string? NumeroSalic { get; set; }
    public string? Resumo { get; set; }
    public string? Modalidades { get; set; }
    public string? Objetivo { get; set; }
    public string? Justificativa { get; set; }
    public string? Metodologia { get; set; }
    public Segmento Segmento { get; set; }
    public ProjetoStatus Status { get; set; } = ProjetoStatus.Incluido;
    public TarefaPrioridade Prioridade { get; set; } = TarefaPrioridade.Media;
    public DateTime? DtPrevistaInicio { get; set; }
    public DateTime? DtPrevistaFim { get; set; }
    public DateTime? DtAprovacao { get; set; }
    public int? PublicoEstimado { get; set; }
    public string? ResumoIA { get; set; } // resumo gerado pela IA
    public Guid EmpresaId { get; set; }
    public Guid UsuarioId { get; set; }

    // Navegação
    public Empresa Empresa { get; set; } = null!;
    public Usuario Proprietario { get; set; } = null!;
    public ICollection<ProjetoUsuario> UsuariosDoProjeto { get; set; } = new List<ProjetoUsuario>();
    public ICollection<ProjetoAtividade> AtividadesDoProjeto { get; set; } = new List<ProjetoAtividade>();
    public ICollection<ProjetoDocumento> Documentos { get; set; } = new List<ProjetoDocumento>();
    public ICollection<ProjetoEvento> Eventos { get; set; } = new List<ProjetoEvento>();
    public ICollection<ProjetoHistoricoStatus> HistoricoDoStatus { get; set; } = new List<ProjetoHistoricoStatus>();
}
