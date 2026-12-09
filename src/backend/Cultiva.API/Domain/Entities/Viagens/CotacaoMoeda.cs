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

    /// <summary>
    /// Cotação montada em memória a partir da taxa fixa de uma viagem (não existe na tabela).
    /// Id vazio: ao congelar uma compra com ela, não há CotacaoCongeladaId para gravar.
    /// </summary>
    public static CotacaoMoeda Fixa(int moedaId, decimal taxa) => new()
    {
        Id = Guid.Empty,
        MoedaId = moedaId,
        Taxa = taxa
    };

    public bool EhFixa => Id == Guid.Empty;
}
