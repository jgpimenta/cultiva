namespace Cultiva.API.Domain.Entities.Viagens;

// =============================================================================
// COTAÇÃO (histórico manual, nunca sobrescrito)
// Não herda BaseEntity: a tabela não tem Ativo nem DtAtualizacao.
// =============================================================================

public class CotacaoMoeda
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int MoedaId { get; set; }
    public Moeda Moeda { get; set; } = null!;

    /// <summary>Quanto vale 1 unidade da moeda em BRL.</summary>
    public decimal Taxa { get; set; }

    /// <summary>Data e hora informadas pelo usuário (ex.: quando copiou da Wise).</summary>
    public DateTimeOffset DataHoraRegistro { get; set; }

    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public DateTime DtCriacao { get; set; } = DateTime.UtcNow;
}
