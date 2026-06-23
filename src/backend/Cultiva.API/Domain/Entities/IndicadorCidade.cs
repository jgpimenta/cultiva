namespace Cultiva.API.Domain.Entities;

public class IndicadorCidade : BaseEntity
{
    public Guid CidadeId { get; set; }
    public Cidade Cidade { get; set; } = null!;

    // Ano de referência dos dados — permite manter histórico por censo/estimativa
    public int AnoReferencia { get; set; }

    // ─── Dados Populacionais (Censo IBGE / SIDRA) ───────────────────────
    public long Populacao { get; set; }
    public decimal DensidadeDemografica { get; set; }   // hab/km²
    public decimal RendaMediaPerCapita { get; set; }    // em reais
    public decimal IDHM { get; set; }                   // 0 a 1

    // ─── Faixas Etárias (% da população) ────────────────────────────────
    public decimal PercPopulacao0a14 { get; set; }
    public decimal PercPopulacao15a24 { get; set; }     // público jovem — relevante para shows
    public decimal PercPopulacao25a44 { get; set; }     // público adulto — principal consumidor cultural
    public decimal PercPopulacao45a64 { get; set; }
    public decimal PercPopulacao65mais { get; set; }

    // ─── Equipamentos Culturais (IBGE - MUNIC / SNIIC) ──────────────────
    public int QtdTeatros { get; set; }
    public int QtdCinemas { get; set; }
    public int QtdCasasShow { get; set; }
    public int QtdMuseus { get; set; }
    public int QtdBibliotecas { get; set; }
    public int QtdCentrosCulturais { get; set; }
    public int QtdEspacosMulticulturais { get; set; }

    // ─── Equipamentos Esportivos e de Grande Porte ───────────────────────
    public int QtdEstadios { get; set; }
    public int QtdArenas { get; set; }
    public int QtdGinasios { get; set; }

    // ─── Indicadores Calculados (preenchidos pela IA) ────────────────────
    // Índice de potencial cultural — calculado e atualizado pela camada de IA
    public decimal? IndicePotencialCultural { get; set; }
    // Déficit de equipamentos em relação à população
    public decimal? IndiceDeficitCultural { get; set; }

    // Fonte dos dados — para rastreabilidade e auditoria da IA
    public string FonteDados { get; set; } = string.Empty;  // ex: "IBGE Censo 2022", "MUNIC 2023"
}
