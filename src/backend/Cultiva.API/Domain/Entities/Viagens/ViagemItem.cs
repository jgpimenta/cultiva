namespace Cultiva.API.Domain.Entities.Viagens;

public class ViagemItem : BaseEntity
{
    public Guid ViagemProjetoId { get; set; }
    public ViagemProjeto Projeto { get; set; } = null!;

    public Guid? ViagemCidadeId { get; set; }
    public ViagemCidade? Cidade { get; set; }

    public int ViagemCategoriaId { get; set; }
    public ViagemCategoria Categoria { get; set; } = null!;

    public string Descricao { get; set; } = string.Empty;
    public decimal ValorOriginal { get; set; }
    public int MoedaId { get; set; }
    public Moeda Moeda { get; set; } = null!;

    // ---- Congelamento (preenchido somente quando Comprado = true) ----
    public bool Comprado { get; set; }
    public DateTimeOffset? DataCompra { get; set; }
    public Guid? CotacaoCongeladaId { get; set; }
    public CotacaoMoeda? CotacaoCongelada { get; set; }
    public decimal? ValorBrlCongelado { get; set; }

    public string? Observacoes { get; set; }
    public string? Link { get; set; }

    /// <summary>
    /// Item fora dos totais (ex.: opção de hospedagem que não foi escolhida).
    /// Continua na lista para consulta. Item comprado sempre conta.
    /// </summary>
    public bool Desconsiderado { get; set; }

    /// <summary>
    /// Instruções de transporte público geradas por IA (só para item comprado, para não gastar tokens à toa).
    /// </summary>
    public string? ComoChegar { get; set; }
    public DateTimeOffset? ComoChegarGeradoEm { get; set; }

    // ---- Extensões 1:1 (no máximo uma, conforme a categoria) ----
    public ViagemItemTransporte? Transporte { get; set; }
    public ViagemItemHospedagem? Hospedagem { get; set; }

    /// <summary>
    /// Marca o item como comprado e congela o valor em BRL com a cotação informada.
    /// Para moeda BRL, o valor já é o próprio valor em BRL e não há cotação.
    /// </summary>
    public void Comprar(DateTimeOffset dataCompra, CotacaoMoeda? cotacao)
    {
        decimal valorBrl;

        if (MoedaId == Moeda.BrlId)
        {
            CotacaoCongeladaId = null;
            valorBrl = ValorOriginal;
        }
        else
        {
            if (cotacao is null)
                throw new InvalidOperationException("Não há cotação cadastrada para esta moeda.");

            if (cotacao.MoedaId != MoedaId)
                throw new InvalidOperationException("A cotação informada não corresponde à moeda do item.");

            // Taxa fixa da viagem não é uma linha de CotacaoMoeda: guarda só o valor congelado
            CotacaoCongeladaId = cotacao.EhFixa ? null : cotacao.Id;
            valorBrl = Math.Round(ValorOriginal * cotacao.Taxa, 2, MidpointRounding.AwayFromZero);
        }

        Comprado = true;
        Desconsiderado = false; // comprou, então conta no total
        DataCompra = dataCompra;
        ValorBrlCongelado = valorBrl;
        DtAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// Desmarca a compra. Apaga o congelamento (decisão do usuário: sem histórico),
    /// e o item volta a flutuar com a cotação mais recente.
    /// </summary>
    public void Desmarcar()
    {
        Comprado = false;
        DataCompra = null;
        CotacaoCongeladaId = null;
        ValorBrlCongelado = null;
        DtAtualizacao = DateTime.UtcNow;
    }
}
