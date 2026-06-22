namespace Cultiva.API.Domain.Entities;

public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime DtCriacao { get; set; } = DateTime.UtcNow;
    public DateTime? DtAtualizacao { get; set; }
    public bool Ativo { get; set; } = true;
}