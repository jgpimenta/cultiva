namespace Cultiva.API.Application.DTOs.Viagens;

public class ValorMultiMoedaDTO
{
    /// <summary>Valor base em BRL.</summary>
    public decimal Brl { get; set; }

    /// <summary>Valor convertido para cada moeda solicitada (chave = código ISO).</summary>
    public Dictionary<string, decimal?> Convertidos { get; set; } = new();
}

public class ValoresDTO
{
    /// <summary>Itens comprados, pelo valor congelado.</summary>
    public ValorMultiMoedaDTO Realizado { get; set; } = new();

    /// <summary>Itens não comprados, pela cotação atual.</summary>
    public ValorMultiMoedaDTO Pendente { get; set; } = new();

    /// <summary>Realizado + Pendente.</summary>
    public ValorMultiMoedaDTO Total { get; set; } = new();

    /// <summary>Itens que não entraram no cálculo por falta de cotação.</summary>
    public int ItensSemCotacao { get; set; }
}

public class ResumoCategoriaDTO
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public ValoresDTO Valores { get; set; } = new();

    /// <summary>Valor planejado em BRL para a categoria (null = não definido).</summary>
    public decimal? Planejado { get; set; }
}

public class ValorPlanejadoRequestDTO
{
    /// <summary>Valor planejado em BRL. Null ou zero remove o planejamento da categoria.</summary>
    public decimal? Valor { get; set; }
}

public class ResumoViagemDTO
{
    public Guid ProjetoId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public List<string> Moedas { get; set; } = new();
    public List<ResumoCategoriaDTO> Categorias { get; set; } = new();
    public ValoresDTO Totais { get; set; } = new();

    /// <summary>Soma dos valores planejados (null = nenhuma categoria planejada).</summary>
    public decimal? PlanejadoTotal { get; set; }
}

public class ComparativoProjetoDTO
{
    public Guid ProjetoId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public decimal? Realizado { get; set; }
    public decimal? Pendente { get; set; }
    public decimal? Total { get; set; }
    public int ItensSemCotacao { get; set; }
}

public class ComparativoCategoriaDTO
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;

    /// <summary>Total da categoria por projeto (chave = ProjetoId).</summary>
    public Dictionary<Guid, decimal?> Totais { get; set; } = new();
}

public class ComparativoDTO
{
    public string Moeda { get; set; } = string.Empty;
    public List<ComparativoProjetoDTO> Projetos { get; set; } = new();
    public List<ComparativoCategoriaDTO> Categorias { get; set; } = new();
}
