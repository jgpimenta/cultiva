using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

/// <summary>
/// Representa uma empresa cadastrada no sistema.
/// Pode ser uma produtora cultural, patrocinadora ou qualquer outro tipo de organização.
/// </summary>
public class Empresa : BaseEntity
{
    // -------------------------------------------------------------------------
    // Atributos principais
    // -------------------------------------------------------------------------

    public string RazaoSocial { get; set; } = string.Empty;
    public string NomeFantasia { get; set; } = string.Empty;
    public string? CNPJ { get; set; }
    public TipoEmpresa TipoEmpresa { get; set; }
    public string? TelefoneComercial { get; set; } = string.Empty;
    public string? Whatsapp { get; set; } = string.Empty;
    public string? InscricaoEstadual { get; set; }
    public DateTime? DtConstituicao { get; set; }
    public string? Observacao { get; set; }
    public string? Email { get; set; }
    public string? Site { get; set; }
    public string? Instagram { get; set; }
    public string? Facebook { get; set; }
    public string? Linkedin { get; set; }
    public string? TikTok { get; set; }

    // -------------------------------------------------------------------------
    // Relacionamentos (propriedades de navegação do Entity Framework)
    // -------------------------------------------------------------------------

    /// <summary>
    /// Usuários vinculados a esta empresa.
    /// Uma empresa pode ter vários usuários associados.
    /// </summary>
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();

    /// <summary>
    /// Projetos pertencentes a esta empresa.
    /// Uma empresa pode gerenciar múltiplos projetos culturais.
    /// </summary>
    public ICollection<Projeto> Projetos { get; set; } = new List<Projeto>();

    // -------------------------------------------------------------------------
    // Métodos de negócio
    // -------------------------------------------------------------------------

    /// <summary>
    /// Atualiza as informações de contato da empresa de forma centralizada.
    /// Útil quando apenas os dados de contato precisam ser modificados.
    /// </summary>
    /// <param name="email">Novo e-mail de contato.</param>
    /// <param name="telefone">Novo telefone comercial.</param>
    /// <param name="whatsapp">Novo número de WhatsApp.</param>
    public void AtualizarContato(string? email, string? telefone, string? whatsapp)
    {
        if (email != null) Email = email;
        if (telefone != null) TelefoneComercial = telefone;
        if (whatsapp != null) Whatsapp = whatsapp;
    }

    /// <summary>
    /// Atualiza os links de redes sociais da empresa.
    /// Apenas os valores não nulos serão atualizados.
    /// </summary>
    public void AtualizarRedesSociais(string? site, string? instagram, string? facebook, string? linkedin, string? tiktok)
    {
        if (site != null) Site = site;
        if (instagram != null) Instagram = instagram;
        if (facebook != null) Facebook = facebook;
        if (linkedin != null) Linkedin = linkedin;
        if (tiktok != null) TikTok = tiktok;
    }

    /// <summary>
    /// Verifica se a empresa possui projetos ativos associados.
    /// Útil para impedir exclusões indevidas.
    /// </summary>
    /// <returns>True se houver pelo menos um projeto ativo; caso contrário, False.</returns>
    public bool PossuiProjetosAtivos()
    {
        return Projetos.Any(p => p.Ativo);
    }

    /// <summary>
    /// Verifica se a empresa pode ser desativada com segurança.
    /// Regra de negócio: uma empresa só pode ser desativada se não tiver projetos ativos.
    /// </summary>
    /// <returns>True se puder ser desativada; caso contrário, False.</returns>
    public bool PodeSerDesativada()
    {
        return !PossuiProjetosAtivos();
    }
}