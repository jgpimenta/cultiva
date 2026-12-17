using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Application.DTOs.Studio;

public class StudioGravacaoCriarDTO
{
    public string CaminhoPasta { get; set; } = string.Empty;
}

public class StudioGravacaoDTO
{
    public Guid Id { get; set; }
    public Guid IdeiaId { get; set; }
    public string CaminhoPasta { get; set; } = string.Empty;
    public StudioGravacaoStatus Status { get; set; }
    public string? Mensagem { get; set; }
    public int TotalClipes { get; set; }
    public decimal DuracaoTotalSeg { get; set; }
    public DateTime DtCriacao { get; set; }
    public StudioTarefaDTO? TarefaAtiva { get; set; }
}

public class StudioClipeDTO
{
    public Guid Id { get; set; }
    public Guid GravacaoId { get; set; }
    public string NomeArquivo { get; set; } = string.Empty;
    public int Ordem { get; set; }
    public decimal DuracaoSeg { get; set; }
    public int Largura { get; set; }
    public int Altura { get; set; }
    public decimal Fps { get; set; }
    public DateTime? DtGravacao { get; set; }
    public StudioClipeClassificacao Classificacao { get; set; }
    public decimal ProporcaoFala { get; set; }
    public byte? Nota { get; set; }
    public string? Observacao { get; set; }
    public bool Transcrito { get; set; }

    /// <summary>Começo da fala, para a lista (só no resumo).</summary>
    public string? Previa { get; set; }
}

public class StudioPalavraDTO
{
    public string T { get; set; } = string.Empty;
    public double I { get; set; }
    public double F { get; set; }
    public double P { get; set; }
}

public class StudioTrechoDTO
{
    public Guid Id { get; set; }
    public int Ordem { get; set; }
    public decimal Inicio { get; set; }
    public decimal Fim { get; set; }
    public string Texto { get; set; } = string.Empty;
    public int? GrupoRepeticao { get; set; }
    public bool MelhorDoGrupo { get; set; }
}

public class StudioClipeDetalheDTO : StudioClipeDTO
{
    public List<StudioPalavraDTO> Palavras { get; set; } = new();
    public List<StudioTrechoDTO> Trechos { get; set; } = new();
}

public class StudioClipeAtualizarDTO
{
    public StudioClipeClassificacao Classificacao { get; set; }
    public byte? Nota { get; set; }
    public string? Observacao { get; set; }
}
