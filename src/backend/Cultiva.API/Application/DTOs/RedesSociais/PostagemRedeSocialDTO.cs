using Cultiva.API.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Cultiva.API.Application.DTOs.RedesSociais;

public class PostagemRedeSocialRequestDTO
{
    [Required(ErrorMessage = "O ID do projeto é obrigatório.")]
    public Guid ProjetoId { get; set; }

    [Required(ErrorMessage = "A rede social é obrigatória.")]
    public RedeSocial RedeSocial { get; set; }

    //[Required(ErrorMessage = "A data de publicação é obrigatória.")]
    public DateTime? DtPublicacao { get; set; }

    [Required(ErrorMessage = "O tipo de conteúdo é obrigatório.")]
    public FormatoPostagem FormatoDaPostagem { get; set; }

    [Required(ErrorMessage = "O título é obrigatório.")]
    [StringLength(200, ErrorMessage = "O título não pode exceder 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    public string? TemaPauta { get; set; }

    public string? CTA { get; set; }

    public string? Legenda { get; set; }

    public ObjetivoPostagem ObjetivoDaPostagem { get; set; }

    public StatusPostagem? Status { get; set; }
    public string? Link { get; set; }

    [Required(ErrorMessage = "O ID do usuário responsável é obrigatório.")]
    public Guid UsuarioResponsavelId { get; set; }
}

public class PostagemRedeSocialResponseDTO
{
    public Guid Id { get; set; }
    public Guid? ProjetoId { get; set; }
    public string? ProjetoTitulo { get; set; }
    public RedeSocial RedeSocial { get; set; }
    public DateTime? DtPublicacao { get; set; }
    public FormatoPostagem FormatoDaPostagem { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? TemaPauta { get; set; }
    public string? CTA { get; set; }
    public string? Legenda { get; set; }
    public ObjetivoPostagem ObjetivoDaPostagem { get; set; }
    public StatusPostagem Status { get; set; }
    public string? Link { get; set; }
    public DateTime DtCriacao { get; set; }
    public DateTime? DtAtualizacao { get; set; }
}

public class AlterarStatusPostagemDTO
{
    [Required(ErrorMessage = "O novo status é obrigatório.")]
    public StatusPostagem NovoStatus { get; set; }
}