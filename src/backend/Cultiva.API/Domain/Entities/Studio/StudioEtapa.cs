using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities.Studio;

/// <summary>Uma tarefa do workflow de um vídeo.</summary>
public class StudioEtapa : BaseEntity
{
    public Guid ProducaoId { get; set; }
    public StudioProducao Producao { get; set; } = null!;

    /// <summary>De onde a etapa foi copiada. Vazio = criada só neste vídeo.</summary>
    public Guid? ModeloId { get; set; }

    public StudioEtapaTipo Tipo { get; set; }
    public StudioFase Fase { get; set; }
    public int Ordem { get; set; }
    public string Nome { get; set; } = string.Empty;
    public StudioEtapaStatus Status { get; set; } = StudioEtapaStatus.Pendente;

    /// <summary>Orientações do usuário para esta etapa; também vão para a IA.</summary>
    public string? Instrucoes { get; set; }

    /// <summary>O que saiu da etapa: texto da ideia, roteiro, conceito da thumb, links, anotações.</summary>
    public string? Conteudo { get; set; }

    /// <summary>[{"texto":"Conferir o áudio","feito":true}, ...]</summary>
    public string? ChecklistJson { get; set; }

    public DateTime? DtConclusao { get; set; }
}

/// <summary>Modelo de etapa do usuário: é copiado para cada vídeo novo.</summary>
public class StudioEtapaModelo : BaseEntity
{
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public StudioEtapaTipo Tipo { get; set; }
    public StudioFase Fase { get; set; }
    public int Ordem { get; set; }
    public string Nome { get; set; } = string.Empty;

    /// <summary>Explicação curta mostrada na etapa.</summary>
    public string? Dica { get; set; }

    /// <summary>Instruções que já vêm preenchidas em cada vídeo novo.</summary>
    public string? Instrucoes { get; set; }

    /// <summary>Um item por linha.</summary>
    public string? Checklist { get; set; }

    /// <summary>Site usado na etapa (Claude, Gemini, Canva...).</summary>
    public string? FerramentaNome { get; set; }
    public string? FerramentaUrl { get; set; }

    /// <summary>Desligada = não entra nos vídeos novos.</summary>
    public bool Ligada { get; set; } = true;
}

/// <summary>Prompt pronto do usuário, reaproveitado em todos os vídeos na etapa correspondente.</summary>
public class StudioPrompt : BaseEntity
{
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public Guid ModeloId { get; set; }
    public StudioEtapaModelo Modelo { get; set; } = null!;

    public string Titulo { get; set; } = string.Empty;

    /// <summary>Aceita variáveis: {{titulo}}, {{ideia}}, {{transcricao}}...</summary>
    public string Texto { get; set; } = string.Empty;
    public int Ordem { get; set; }
}
