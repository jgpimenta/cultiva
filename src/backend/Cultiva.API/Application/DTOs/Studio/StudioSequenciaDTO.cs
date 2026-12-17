using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Application.DTOs.Studio;

public class StudioSequenciaItemDTO
{
    public Guid? Id { get; set; }
    public Guid ClipeId { get; set; }
    public int Ordem { get; set; }
    public decimal Inicio { get; set; }
    public decimal Fim { get; set; }

    /// <summary>Intervalos removidos dentro da janela: [[inicio, fim], ...].</summary>
    public List<decimal[]> Cortes { get; set; } = new();

    public StudioPapel Papel { get; set; } = StudioPapel.Corpo;
    public decimal? EnquadramentoX { get; set; }
    public string? Rotulo { get; set; }

    // Só leitura
    public string? ClipeNome { get; set; }
    public int ClipeLargura { get; set; }
    public int ClipeAltura { get; set; }
}

public class StudioExportarDTO
{
    public bool NormalizarVolume { get; set; } = true;
    public bool GerarSrt { get; set; } = true;
}

public class StudioShortSugestaoDTO
{
    public Guid ClipeId { get; set; }
    public string ClipeNome { get; set; } = string.Empty;
    public decimal Inicio { get; set; }
    public decimal Fim { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Gancho { get; set; } = string.Empty;
    public string Motivo { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;
}

public class StudioShortAceitarDTO
{
    public Guid ClipeId { get; set; }
    public decimal Inicio { get; set; }
    public decimal Fim { get; set; }
    public string Titulo { get; set; } = string.Empty;
}
