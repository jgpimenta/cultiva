// =============================================================================
// IMPORTAÇÃO DE ITEM COM IA (PDF, imagem, link, Google Drive)
// O resultado é só um RASCUNHO: o usuário confere no formulário antes de salvar.
// =============================================================================

namespace Cultiva.API.Application.DTOs.Viagens;

public class ImportacaoResultadoDTO
{
    /// <summary>Ex.: "passagem.pdf" ou o link informado.</summary>
    public string Fonte { get; set; } = string.Empty;

    /// <summary>Um rascunho por item encontrado (ex.: ida e volta = 2 itens).</summary>
    public List<ItemImportadoDTO> Itens { get; set; } = new();

    /// <summary>Avisos gerais (ex.: o site bloqueou a leitura e só a URL foi usada).</summary>
    public List<string> Avisos { get; set; } = new();
}

public class ItemImportadoDTO
{
    public int? ViagemCategoriaId { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public decimal? ValorOriginal { get; set; }
    public int? MoedaId { get; set; }
    public string? Link { get; set; }
    public string? Observacoes { get; set; }

    /// <summary>"nenhum", "transporte" ou "hospedagem".</summary>
    public string TipoDetalhe { get; set; } = "nenhum";
    public TransporteImportadoDTO? Transporte { get; set; }
    public HospedagemImportadaDTO? Hospedagem { get; set; }

    /// <summary>Cidade do roteiro à qual o item pertence (quando já existe).</summary>
    public Guid? ViagemCidadeId { get; set; }

    /// <summary>Cidade que ainda não está no roteiro: o usuário confirma os dias e adiciona.</summary>
    public CidadeSugeridaDTO? CidadeSugerida { get; set; }

    /// <summary>Endereço de hospedagem para gravar numa cidade que já existe e ainda não tem endereço.</summary>
    public string? EnderecoParaCidade { get; set; }

    public List<string> Avisos { get; set; } = new();
}

/// <summary>Datas e horas na hora local do lugar, formato "yyyy-MM-ddTHH:mm" (como o input datetime-local).</summary>
public class TransporteImportadoDTO
{
    public int? TipoTransporteId { get; set; }
    public string? Origem { get; set; }
    public string? Destino { get; set; }
    public string? DataHoraSaida { get; set; }
    public string? DataHoraChegada { get; set; }
    public int? TempoViagemMinutos { get; set; }
}

public class HospedagemImportadaDTO
{
    public string? NomeLocal { get; set; }
    public string? Endereco { get; set; }
    public string? LinkReserva { get; set; }
    public string? CheckIn { get; set; }
    public string? CheckOut { get; set; }
}

public class CidadeSugeridaDTO
{
    public string Cidade { get; set; } = string.Empty;
    public string Pais { get; set; } = string.Empty;
    public DateOnly? DataInicio { get; set; }
    public DateOnly? DataFim { get; set; }
    public string? Endereco { get; set; }
    public int Ordem { get; set; }
}

public class ComoChegarRequestDTO
{
    /// <summary>true = gera de novo mesmo se já existir (gasta tokens).</summary>
    public bool Regerar { get; set; }
}
