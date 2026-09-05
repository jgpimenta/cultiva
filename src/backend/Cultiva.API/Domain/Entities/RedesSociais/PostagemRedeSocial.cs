using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities.RedesSociais;

public class PostagemRedeSocial : BaseEntity
{
    public Guid? ProjetoId { get; set; }
    public RedeSocial RedeSocial { get; set; }
    public DateTime? DtPublicacao { get; set; }
    public FormatoPostagem FormatoDaPostagem { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? TemaPauta { get; set; }
    public string? CTA { get; set; }
    public ObjetivoPostagem ObjetivoDaPostagem { get; set; }
    public StatusPostagem Status { get; set; } = StatusPostagem.Planejado;
    public string? Link { get; set; }
    public string? Legenda { get; set; }

    // Usuário responsável pelo planejamento/produção da postagem.
    public Guid UsuarioResponsavelId { get; set; }

    // Navegação
    public Projeto Projeto { get; set; } = null!;

    public bool PodeSerEditada()
    {
        return Status != StatusPostagem.Publicado && Status != StatusPostagem.Cancelado;
    }
    public void AlterarStatus(StatusPostagem novoStatus)
    {
        Status = novoStatus;
        DtAtualizacao = DateTime.UtcNow;
    }
}

