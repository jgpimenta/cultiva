using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class ProjetoEvento : BaseEntity
{
    public string Titulo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public TipoEvento Tipo { get; set; }
    public DateTime DtEventoInicio { get; set; }
    public DateTime? DtInicioFim { get; set; }          // para eventos com duração
    public string? Local { get; set; }            // endereço físico ou link (online)
    public bool Online { get; set; } = false;
    public int? AudienciaEsperada { get; set; }
    public int? AudienciaReal { get; set; }         // preenchido após o evento
    public string? Notas { get; set; }
    public Guid ProjetoId { get; set; }
    public Guid UsuarioId { get; set; }

    // Navegação
    public Projeto Projeto { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
}
