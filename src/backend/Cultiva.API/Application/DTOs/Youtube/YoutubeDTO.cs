namespace Cultiva.API.Application.DTOs.Youtube;

/// <summary>Situação do canal do YouTube de um projeto.</summary>
public class YoutubeContaDTO
{
    public Guid ProjetoId { get; set; }
    public string ProjetoTitulo { get; set; } = string.Empty;

    /// <summary>false = a API não tem ClientId/ClientSecret/RedirectUri do Google configurados.</summary>
    public bool IntegracaoConfigurada { get; set; }

    public bool Conectada { get; set; }
    public string? CanalId { get; set; }
    public string? CanalTitulo { get; set; }
    public string? CanalHandle { get; set; }
    public string? CanalThumbnail { get; set; }
    public long? Inscritos { get; set; }
    public DateTime? DtInscritos { get; set; }

    public DateTime? DtUltimaSincronizacao { get; set; }
    public List<string> AvisosUltimaSincronizacao { get; set; } = new();
    /// <summary>Período coberto pelos relatórios de impressões e CTR (Reporting API).</summary>
    public DateOnly? ImpressoesDesde { get; set; }
    public DateOnly? ImpressoesAte { get; set; }

    public int TotalLongos { get; set; }
    public int TotalShorts { get; set; }

    /// <summary>Pode conectar ou desconectar a conta (proprietário ou gestor).</summary>
    public bool PodeGerenciarConta { get; set; }

    /// <summary>Pode clicar em "Buscar dados atualizados".</summary>
    public bool PodeAtualizar { get; set; }
}

public class YoutubeParticipacaoDTO
{
    public string Nome { get; set; } = string.Empty;
    public double Percentual { get; set; }
}

/// <summary>Vídeo com os indicadores da coleta (a última, na lista; cada uma, no histórico).</summary>
public class YoutubeVideoDTO
{
    public Guid Id { get; set; }
    public string VideoId { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Link { get; set; } = string.Empty;
    public string? Thumbnail { get; set; }
    public DateTime DtPostagem { get; set; }
    public int DuracaoSegundos { get; set; }
    public bool EhShort { get; set; }

    public DateTime? DtColeta { get; set; }
    public long? Visualizacoes { get; set; }
    public double? HorasExibicao { get; set; }
    public long? InscritosGanhos { get; set; }
    public long? Impressoes { get; set; }
    public double? TaxaCliques { get; set; }
    public double? DuracaoMediaSegundos { get; set; }
    public double? PorcentagemMediaVisualizada { get; set; }
    public double? RetencaoTotal { get; set; }
    public double? Retencao30s { get; set; }
    public List<YoutubeParticipacaoDTO> OrigensTrafego { get; set; } = new();
    public List<YoutubeParticipacaoDTO> Dispositivos { get; set; } = new();
    public long? VisualizacoesEngajadas { get; set; }
    public double? PercentualContinuaram { get; set; }
    public double? PercentualIgnoraram { get; set; }
}

public class YoutubeSincronizacaoResultadoDTO
{
    public DateTime DtColeta { get; set; }
    public int VideosNovos { get; set; }
    public int VideosAtualizados { get; set; }

    /// <summary>Vídeos não públicos (não listados, privados, agendados) que ficaram de fora.</summary>
    public int VideosNaoPublicosIgnorados { get; set; }

    /// <summary>Vídeos que estavam na lista e deixaram de aparecer por não serem públicos.</summary>
    public int VideosOcultados { get; set; }
    public long? Inscritos { get; set; }
    public List<string> Avisos { get; set; } = new();
}
