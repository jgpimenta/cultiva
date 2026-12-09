using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Domain.Entities;

public class Usuario : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public string NomeSocial { get; set; } = string.Empty;
    public string CPF { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public bool EmailConfirmado { get; set; } = false;

    public string? PasswordHash { get; set; } // Pode ser nulo para logins externos
    public bool UsuarioGoogle { get; set; } = false; // Indica se o login é externo (Google, etc.)

    public string? Departamento { get; set; }
    public string? Cargo { get; set; }
    public string? RG { get; set; }
    public string? OrgaoEmissor { get; set; }
    public string? Celular { get; set; }
    public string? Whatsapp { get; set; }
    public string? GoogleId { get; set; }
    public string? Instagram { get; set; }
    public string? Facebook { get; set; }
    public string? Linkedin { get; set; }
    public string? AvatarUrl { get; set; }
    public TipoUsuario? TipoUsuario { get; set; }
    public Genero? Genero { get; set; }
    public Guid? EmpresaId { get; set; }

    /// <summary>
    /// Versão atual dos tokens do usuário. Vai dentro do JWT (claim "ver") e é conferida
    /// a cada requisição: ao sair, desativar o usuário ou mudar o perfil, ela aumenta e
    /// todos os tokens emitidos antes deixam de valer.
    /// </summary>
    public int VersaoToken { get; set; }

    // Navegação
    public Empresa? Empresa { get; set; }
    public ICollection<ProjetoUsuario> ProjetoUsuarios { get; set; } = new List<ProjetoUsuario>();
    public ICollection<ProjetoAtividade> ResponsavelAtividades { get; set; } = new List<ProjetoAtividade>();
    public ICollection<RegistroLogin> UsuariosLogins { get; set; } = new List<RegistroLogin>();

    // Métodos de Negócio
    public void ConfirmarEmail()
    {
        if (!EmailConfirmado)
        {
            EmailConfirmado = true;
        }
    }

    /// <summary>
    /// Define ou atualiza o hash da senha do usuário.
    /// Marca o usuário como não sendo de login externo se uma senha for definida.
    /// </summary>
    /// <param name="passwordHash">O hash da nova senha.</param>
    public void DefinirSenha(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("O hash da senha não pode ser nulo ou vazio.", nameof(passwordHash));
        }
        PasswordHash = passwordHash;
        UsuarioGoogle = false; // Se tem senha, não é email do Google é externo
    }

    /// <summary>
    /// Associa um Google ID ao usuário.
    /// Marca o usuário como sendo de login externo.
    /// </summary>
    /// <param name="googleId">O ID do Google a ser associado.</param>
    public void AssociarGoogleId(string googleId)
    {
        if (string.IsNullOrWhiteSpace(googleId))
        {
            throw new ArgumentException("O Google ID não pode ser nulo ou vazio.", nameof(googleId));
        }
        GoogleId = googleId;
        UsuarioGoogle = true; // Se associou Google ID, usa email do google, não é login externo
    }

    public void DefinirTipoUsuario(TipoUsuario tipo)
    {
        TipoUsuario = tipo;
    }

    /// <summary>Invalida todos os tokens já emitidos para este usuário.</summary>
    public void InvalidarTokens()
    {
        VersaoToken++;
    }

    public bool EhAdministrador => TipoUsuario == Enums.TipoUsuario.Administrador;

    public void AdicionarProjeto(ProjetoUsuario projetoUsuario)
    {
        if (projetoUsuario == null)
        {
            throw new ArgumentNullException(nameof(projetoUsuario));
        }
        ProjetoUsuarios.Add(projetoUsuario);
    }

    public void AtualizarAvatar(string? avatarUrl)
    {
        AvatarUrl = avatarUrl;
    }

    public void RegistrarLogin(RegistroLogin registroLogin)
    {
        if (registroLogin == null)
        {
            throw new ArgumentNullException(nameof(registroLogin));
        }
        UsuariosLogins.Add(registroLogin);
    }
}
