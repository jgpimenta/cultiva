using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class ProjetoUsuario
{
    public Guid ProjetoId { get; set; }
    public Guid UsuarioId { get; set; }
    public FuncaoNoProjeto Role { get; set; } = FuncaoNoProjeto.Visualizador;
    public DateTime DtAssociacao { get; set; } = DateTime.UtcNow;

    // Navegação
    public Projeto Projeto { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
}
