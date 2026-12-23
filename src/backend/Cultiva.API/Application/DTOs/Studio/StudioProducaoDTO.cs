using System.ComponentModel.DataAnnotations;
using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Application.DTOs.Studio;

public class StudioProducaoCriarDTO
{
    [Required(ErrorMessage = "O nome do vídeo é obrigatório.")]
    [StringLength(200, ErrorMessage = "O nome não pode exceder 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    /// <summary>Vai para a etapa Ideia.</summary>
    public string? Ideia { get; set; }

    [StringLength(200, ErrorMessage = "O local não pode exceder 200 caracteres.")]
    public string? Local { get; set; }

    [Range(1, 5, ErrorMessage = "A prioridade vai de 1 a 5.")]
    public byte Prioridade { get; set; } = 3;
    public DateOnly? DataGravacao { get; set; }
    public DateOnly? DataPublicacao { get; set; }
}

public class StudioProducaoAtualizarDTO
{
    [Required(ErrorMessage = "O nome do vídeo é obrigatório.")]
    [StringLength(200, ErrorMessage = "O nome não pode exceder 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "O local não pode exceder 200 caracteres.")]
    public string? Local { get; set; }

    [Range(1, 5, ErrorMessage = "A prioridade vai de 1 a 5.")]
    public byte Prioridade { get; set; } = 3;
    public DateOnly? DataGravacao { get; set; }
    public DateOnly? DataPublicacao { get; set; }

    [StringLength(300, ErrorMessage = "O link não pode exceder 300 caracteres.")]
    public string? UrlYoutube { get; set; }
    public bool Arquivada { get; set; }
}

/// <summary>Cartão do quadro.</summary>
public class StudioProducaoResumoDTO
{
    public Guid Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Local { get; set; }
    public byte Prioridade { get; set; }
    public DateOnly? DataGravacao { get; set; }
    public DateOnly? DataPublicacao { get; set; }
    public string? UrlYoutube { get; set; }
    public bool Arquivada { get; set; }
    public DateTime DtCriacao { get; set; }

    public int TotalEtapas { get; set; }
    public int EtapasProntas { get; set; }

    /// <summary>Próxima etapa a fazer. Vazio = tudo pronto.</summary>
    public string? EtapaAtual { get; set; }
    public StudioFase? FaseAtual { get; set; }

    /// <summary>Ainda falta gravar (o celular mostra só estes). Sem etapa de gravação, vale o planejamento.</summary>
    public bool GravacaoPendente { get; set; }
}

public class StudioProducaoDTO : StudioProducaoResumoDTO
{
    public StudioMetadadosDTO Metadados { get; set; } = new();

    /// <summary>Texto fixo da configuração, anexado à descrição na hora de copiar.</summary>
    public string? RodapeDescricao { get; set; }

    /// <summary>Prompt padrão de título, descrição e capítulos (vale para todos os vídeos).</summary>
    public string? PromptMetadados { get; set; }
    public List<StudioEtapaDTO> Etapas { get; set; } = new();
    public StudioTranscricaoDTO? Transcricao { get; set; }
}

public class StudioMetadadosDTO
{
    [StringLength(200, ErrorMessage = "O título não pode exceder 200 caracteres.")]
    public string? Titulo { get; set; }
    public string? Descricao { get; set; }
    public string? Capitulos { get; set; }

    [StringLength(1000, ErrorMessage = "As tags não podem exceder 1000 caracteres.")]
    public string? Tags { get; set; }

    [StringLength(500, ErrorMessage = "As hashtags não podem exceder 500 caracteres.")]
    public string? Hashtags { get; set; }
    public string? ComentarioFixado { get; set; }
}

public class StudioChecklistItemDTO
{
    public string Texto { get; set; } = string.Empty;
    public bool Feito { get; set; }
}

public class StudioEtapaDTO
{
    public Guid Id { get; set; }
    public Guid? ModeloId { get; set; }
    public StudioEtapaTipo Tipo { get; set; }
    public StudioFase Fase { get; set; }
    public int Ordem { get; set; }
    public string Nome { get; set; } = string.Empty;
    public StudioEtapaStatus Status { get; set; }
    public string? Instrucoes { get; set; }
    public string? Conteudo { get; set; }
    public List<StudioChecklistItemDTO> Checklist { get; set; } = new();
    public DateTime? DtConclusao { get; set; }

    // Vêm do modelo
    public string? Dica { get; set; }
    public string? FerramentaNome { get; set; }
    public string? FerramentaUrl { get; set; }
    public List<StudioPromptDTO> Prompts { get; set; } = new();
}

public class StudioEtapaAtualizarDTO
{
    public StudioEtapaStatus Status { get; set; }
    public string? Instrucoes { get; set; }
    public string? Conteudo { get; set; }
    public List<StudioChecklistItemDTO> Checklist { get; set; } = new();
}

public class StudioEtapaCriarDTO
{
    [Required(ErrorMessage = "O nome da etapa é obrigatório.")]
    [StringLength(100, ErrorMessage = "O nome da etapa não pode exceder 100 caracteres.")]
    public string Nome { get; set; } = string.Empty;
    public StudioFase Fase { get; set; } = StudioFase.Producao;
}

// ── Modelos e prompts ───────────────────────────────────────────────────────

public class StudioEtapaModeloDTO
{
    /// <summary>Vazio = etapa nova.</summary>
    public Guid? Id { get; set; }
    public StudioEtapaTipo Tipo { get; set; } = StudioEtapaTipo.Personalizada;
    public StudioFase Fase { get; set; }

    [Required(ErrorMessage = "O nome da etapa é obrigatório.")]
    [StringLength(100, ErrorMessage = "O nome da etapa não pode exceder 100 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "A dica não pode exceder 500 caracteres.")]
    public string? Dica { get; set; }
    public string? Instrucoes { get; set; }
    public string? Checklist { get; set; }

    [StringLength(60, ErrorMessage = "O nome da ferramenta não pode exceder 60 caracteres.")]
    public string? FerramentaNome { get; set; }

    [StringLength(300, ErrorMessage = "O link da ferramenta não pode exceder 300 caracteres.")]
    public string? FerramentaUrl { get; set; }
    public bool Ligada { get; set; } = true;

    /// <summary>Só leitura: os prompts têm rotas próprias.</summary>
    public List<StudioPromptDTO>? Prompts { get; set; }
}

public class StudioPromptDTO
{
    public Guid Id { get; set; }
    public Guid ModeloId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;
}

public class StudioPromptSalvarDTO
{
    /// <summary>Só na criação.</summary>
    public Guid ModeloId { get; set; }

    [Required(ErrorMessage = "Dê um nome ao prompt.")]
    [StringLength(120, ErrorMessage = "O nome do prompt não pode exceder 120 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escreva o texto do prompt.")]
    public string Texto { get; set; } = string.Empty;
}

// ── Transcrição ─────────────────────────────────────────────────────────────

public class StudioTranscricaoPedirDTO
{
    /// <summary>Pasta ou arquivo de áudio no PC do agente.</summary>
    public string Caminho { get; set; } = string.Empty;
}

public class StudioSegmentoDTO
{
    public double I { get; set; }
    public double F { get; set; }
    public string T { get; set; } = string.Empty;
}

public class StudioTranscricaoDTO
{
    public Guid Id { get; set; }
    public string Caminho { get; set; } = string.Empty;
    public string? Arquivo { get; set; }
    public StudioTranscricaoStatus Status { get; set; }
    public decimal DuracaoSeg { get; set; }
    public DateTime? DtTranscricao { get; set; }
    public List<StudioSegmentoDTO> Segmentos { get; set; } = new();

    /// <summary>Andamento do último pedido ao agente.</summary>
    public StudioTarefaDTO? Tarefa { get; set; }
}

// ── IA ──────────────────────────────────────────────────────────────────────

public class StudioIaPedidoDTO
{
    /// <summary>Prompt com ou sem variáveis ({{titulo}}, {{transcricao}}...).</summary>
    public string Texto { get; set; } = string.Empty;

    /// <summary>Instruções da tela, que podem ainda não estar salvas.</summary>
    public string? Instrucoes { get; set; }
    public bool BuscarWeb { get; set; }
}

public class StudioIaTextoDTO
{
    public string Texto { get; set; } = string.Empty;
}

public class StudioMetadadosGerarDTO
{
    public string? Instrucoes { get; set; }

    /// <summary>Prompt pronto escolhido pelo usuário (opcional).</summary>
    public string? Prompt { get; set; }
}

/// <summary>Proposta da IA. Nada é gravado: o usuário escolhe o que usar.</summary>
public class StudioMetadadosPropostaDTO
{
    public List<string> Titulos { get; set; } = new();
    public string Descricao { get; set; } = string.Empty;
    public string Capitulos { get; set; } = string.Empty;
    public string Tags { get; set; } = string.Empty;
    public string Hashtags { get; set; } = string.Empty;
    public string ComentarioFixado { get; set; } = string.Empty;
    public List<string> Avisos { get; set; } = new();
}
