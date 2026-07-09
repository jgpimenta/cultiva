using Azure.Core;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Auth;
using Cultiva.API.Infrastructure.Data.Context;
using Google.Apis.Auth;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;

namespace Cultiva.API.Application.Services;

public class UsuarioService
{
    private readonly CultivaDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<UsuarioService> _logger;

    public UsuarioService(
        CultivaDbContext context,
        IConfiguration configuration,
        ILogger<UsuarioService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Cria um novo usuário no sistema.
    /// </summary>
    /// <param name="usuario">O objeto Usuario a ser criado.</param>
    /// <param name="senha">A senha do usuário (será hashed).</param>
    /// <returns>O usuário criado, ou null se já existir um usuário com o mesmo email.</returns>
    public async Task<Usuario?> NovoUsuarioAsync(Usuario usuario, string? senha = null)
    {
        if (await _context.Usuarios.AnyAsync(u => u.Email == usuario.Email))
        {
            _logger.LogWarning("Tentativa de criar usuário com email já existente: {Email}", usuario.Email);
            return null;
        }

        if (!string.IsNullOrWhiteSpace(senha))
        {
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(senha);
            usuario.DefinirSenha(passwordHash);
            usuario.UsuarioGoogle = false;
        }
        else
        {
            // Email do Google
            usuario.UsuarioGoogle = true;
        }

        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Usuário criado com sucesso: {UsuarioId}", usuario.Id);
        return usuario;
    }

    /// <summary>
    /// Atualiza os dados de um usuário existente.
    /// </summary>
    /// <param name="usuarioAtualizado">O objeto Usuario com os dados a serem atualizados.</param>
    /// <returns>True se o usuário foi atualizado com sucesso, False caso contrário.</returns>
    public async Task<bool> AtualizarUsuarioAsync(Usuario usuarioAtualizado)
    {
        var usuarioExistente = await _context.Usuarios.FindAsync(usuarioAtualizado.Id);

        if (usuarioExistente == null)
        {
            _logger.LogWarning("Tentativa de atualizar usuário não encontrado: {UsuarioId}", usuarioAtualizado.Id);
            return false;
        }

        // Atualiza as propriedades do usuário existente com base no usuarioAtualizado
        // Aplica as mudanças APENAS se o campo foi fornecido no patchDto
        if (usuarioAtualizado.Nome != null) usuarioExistente.Nome = usuarioAtualizado.Nome;
        if (usuarioAtualizado.NomeSocial != null) usuarioExistente.NomeSocial = usuarioAtualizado.NomeSocial;
        if (usuarioAtualizado.CPF != null) usuarioExistente.CPF = usuarioAtualizado.CPF;
        if (usuarioAtualizado.Email != null) usuarioExistente.Email = usuarioAtualizado.Email;
        if (usuarioAtualizado.Departamento != null) usuarioExistente.Departamento = usuarioAtualizado.Departamento;
        if (usuarioAtualizado.Cargo != null) usuarioExistente.Cargo = usuarioAtualizado.Cargo;
        if (usuarioAtualizado.RG != null) usuarioExistente.RG = usuarioAtualizado.RG;
        if (usuarioAtualizado.OrgaoEmissor != null) usuarioExistente.OrgaoEmissor = usuarioAtualizado.OrgaoEmissor;
        if (usuarioAtualizado.Celular != null) usuarioExistente.Celular = usuarioAtualizado.Celular;
        if (usuarioAtualizado.Whatsapp != null) usuarioExistente.Whatsapp = usuarioAtualizado.Whatsapp;
        if (usuarioAtualizado.Instagram != null) usuarioExistente.Instagram = usuarioAtualizado.Instagram;
        if (usuarioAtualizado.Facebook != null) usuarioExistente.Facebook = usuarioAtualizado.Facebook;
        if (usuarioAtualizado.Linkedin != null) usuarioExistente.Linkedin = usuarioAtualizado.Linkedin;
        if (usuarioAtualizado.AvatarUrl != null) usuarioExistente.AvatarUrl = usuarioAtualizado.AvatarUrl;
        if (usuarioAtualizado.TipoUsuario.Value != 0) usuarioExistente.TipoUsuario = usuarioAtualizado.TipoUsuario.Value;
        if (usuarioAtualizado.Genero.Value != 0) usuarioExistente.Genero = usuarioAtualizado.Genero.Value;
        if (usuarioAtualizado.EmpresaId.HasValue) usuarioExistente.EmpresaId = usuarioAtualizado.EmpresaId;

        usuarioExistente.DtAtualizacao = DateTime.UtcNow; // Atualiza a data de modificação

        // Não atualizamos PasswordHash, EmailConfirmado, IsLoginExterno ou GoogleId diretamente aqui.
        // Estes devem ser tratados por métodos específicos (DefinirSenha, ConfirmarEmailUsuario, AssociarGoogleId).

        _context.Usuarios.Update(usuarioExistente);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Usuário atualizado com sucesso: {UsuarioId}", usuarioExistente.Id);

        return true;
    }

    /// <summary>
    /// Obtém um usuário pelo seu ID.
    /// </summary>
    /// <param name="usuarioId">O ID do usuário.</param>
    /// <returns>O objeto Usuario correspondente, ou null se não encontrado.</returns>
    public async Task<Usuario?> ObterUsuarioPorIdAsync(Guid usuarioId)
    {
        return await _context.Usuarios.FindAsync(usuarioId);
    }

    /// <summary>
    /// Obtém um usuário pelo seu endereço de e-mail.
    /// </summary>
    /// <param name="email">O endereço de e-mail do usuário.</param>
    /// <returns>O objeto Usuario correspondente, ou null se não encontrado.</returns>
    public async Task<Usuario?> ObterUsuarioPorEmailAsync(string email)
    {
        return await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email);
    }

    /// <summary>
    /// Obtém um usuário pelo seu número do CPF.
    /// </summary>
    /// <param cpf="email">O npumero de CPF do usuário.</param>
    /// <returns>O objeto Usuario correspondente, ou null se não encontrado.</returns>
    public async Task<Usuario?> ObterUsuarioPorCpfAsync(string cpf)
    {
        return await _context.Usuarios.FirstOrDefaultAsync(u => u.CPF == cpf);
    }

    /// <summary>
    /// Obtém um usuário pelo seu nome completo.
    /// </summary>
    /// <param name="nome">O nome completo do usuário.</param>
    /// <returns>O objeto Usuario correspondente, ou null se não encontrado.</returns>
    public async Task<Usuario?> ObterUsuarioPorNomeAsync(string nome)
    {
        return await _context.Usuarios.FirstOrDefaultAsync(u => u.Nome == nome);
    }

    /// <summary>
    /// Pesquisa usuários com base em critérios fornecidos.
    /// </summary>
    /// <param name="nome">Nome do usuário para pesquisa (parcial).</param>
    /// <param name="email">Email do usuário para pesquisa (parcial).</param>
    /// <param name="cpf">CPF do usuário para pesquisa (exato).</param>
    /// <param name="departamento">Departamento do usuário para pesquisa (parcial).</param>
    /// <param name="tipoUsuario">Tipo de usuário para pesquisa.</param>
    /// <returns>Uma lista de usuários que correspondem aos critérios.</returns>
    public async Task<IEnumerable<Usuario>> PesquisarUsuariosAsync(
        string? nome = null,
        string? email = null,
        string? cpf = null,
        string? departamento = null,
        TipoUsuario? tipoUsuario = null)
    {
        IQueryable<Usuario> query = _context.Usuarios;

        if (!string.IsNullOrWhiteSpace(nome))
        {
            query = query.Where(u => u.Nome.Contains(nome));
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            query = query.Where(u => u.Email.Contains(email));
        }

        if (!string.IsNullOrWhiteSpace(cpf))
        {
            query = query.Where(u => u.CPF == cpf);
        }

        if (!string.IsNullOrWhiteSpace(departamento))
        {
            query = query.Where(u => u.Departamento != null && u.Departamento.Contains(departamento));
        }

        if (tipoUsuario.HasValue)
        {
            query = query.Where(u => u.TipoUsuario == tipoUsuario.Value);
        }

        return await query.ToListAsync();
    }

    /// <summary>
    /// Deleta um usuário do sistema.
    /// </summary>
    /// <param name="usuarioId">O ID do usuário a ser deletado.</param>
    /// <returns>True se o usuário foi deletado com sucesso, False caso contrário.</returns>
    public async Task<bool> DeletarUsuarioAsync(Guid usuarioId)
    {
        var usuario = await _context.Usuarios.FindAsync(usuarioId);
        if (usuario == null)
        {
            _logger.LogWarning("Tentativa de deletar usuário não encontrado: {UsuarioId}", usuarioId);
            return false;
        }

        _context.Usuarios.Remove(usuario);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Usuário deletado com sucesso: {UsuarioId}", usuarioId);
        return true;
    }

    public async Task<bool> ConfirmarEmailUsuarioAsync(Guid usuarioId)
    {
        var usuario = await _context.Usuarios.FindAsync(usuarioId);

        if (usuario == null) return false; // Usuário não encontrado

        if (usuario.EmailConfirmado) return true; // E-mail já estava confirmado

        usuario.ConfirmarEmail();
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> DefinirSenhaUsuarioAsync(Guid usuarioId, string novaSenhaHash)
    {
        var usuario = await _context.Usuarios.FindAsync(usuarioId);

        if (usuario == null) return false; // Usuário não encontrado

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(novaSenhaHash);

        usuario.DefinirSenha(passwordHash);
        await _context.SaveChangesAsync();

        return true;
    }
}

