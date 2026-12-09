using Cultiva.API.Application.DTOs;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services;

/// <summary>
/// Cadastro de quem pode entrar no Cultiva (usado pela tela de usuários do superadministrador).
/// O login com o Google só aceita e-mails cadastrados aqui.
/// </summary>
public class GestaoUsuarioService
{
    private readonly CultivaDbContext _context;
    private readonly ILogger<GestaoUsuarioService> _logger;

    public GestaoUsuarioService(CultivaDbContext context, ILogger<GestaoUsuarioService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>Todos os usuários, inclusive os desativados.</summary>
    public async Task<List<UsuarioGestaoDTO>> ListarAsync()
    {
        return await _context.Usuarios
            .IgnoreQueryFilters()
            .AsNoTracking()
            .OrderByDescending(u => u.Ativo)
            .ThenBy(u => u.Nome)
            .Select(u => new UsuarioGestaoDTO
            {
                Id = u.Id,
                Nome = u.Nome,
                Email = u.Email,
                Administrador = u.TipoUsuario == TipoUsuario.Administrador,
                Ativo = u.Ativo,
                JaEntrou = u.GoogleId != null,
                AvatarUrl = u.AvatarUrl,
                DtCriacao = u.DtCriacao
            })
            .ToListAsync();
    }

    public async Task<UsuarioGestaoDTO> CadastrarAsync(CadastrarUsuarioDTO dto)
    {
        var email = AutenticacaoService.NormalizarEmail(dto.Email);
        var nome = dto.Nome.Trim();

        var jaExiste = await _context.Usuarios.IgnoreQueryFilters().AnyAsync(u => u.Email == email);
        if (jaExiste)
        {
            throw new ArgumentException("Já existe um usuário com este e-mail.");
        }

        var usuario = new Usuario
        {
            Nome = nome,
            Email = email,
            CPF = string.Empty,
            TipoUsuario = dto.Administrador ? TipoUsuario.Administrador : TipoUsuario.Colaborador,
            Genero = Genero.NaoInformado,
            UsuarioGoogle = true,
            EmailConfirmado = false
        };

        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Usuário cadastrado pelo administrador: {Email}", email);
        return Mapear(usuario);
    }

    public async Task<UsuarioGestaoDTO> AtualizarAsync(Guid id, AtualizarUsuarioDTO dto, Guid administradorLogadoId)
    {
        var usuario = await BuscarAsync(id);

        if (id == administradorLogadoId && !dto.Administrador)
        {
            throw new ArgumentException("Você não pode tirar o seu próprio perfil de superadministrador.");
        }

        usuario.Nome = dto.Nome.Trim();

        var novoTipo = dto.Administrador ? TipoUsuario.Administrador : TipoUsuario.Colaborador;
        var eraAdministrador = usuario.EhAdministrador;
        if (eraAdministrador != dto.Administrador)
        {
            usuario.DefinirTipoUsuario(novoTipo);
            // O perfil vai dentro do token: força um novo login para valer na hora
            usuario.InvalidarTokens();
        }

        usuario.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return Mapear(usuario);
    }

    public async Task<UsuarioGestaoDTO> AlterarAtivoAsync(Guid id, bool ativo, Guid administradorLogadoId)
    {
        if (id == administradorLogadoId && !ativo)
        {
            throw new ArgumentException("Você não pode desativar o seu próprio acesso.");
        }

        var usuario = await BuscarAsync(id);
        usuario.Ativo = ativo;
        if (!ativo)
        {
            // Desativado sai na hora, em todos os navegadores
            usuario.InvalidarTokens();
        }

        usuario.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Usuário {Email} {Situacao} pelo administrador", usuario.Email, ativo ? "ativado" : "desativado");
        return Mapear(usuario);
    }

    private async Task<Usuario> BuscarAsync(Guid id)
    {
        return await _context.Usuarios.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id)
            ?? throw new KeyNotFoundException("Usuário não encontrado.");
    }

    private static UsuarioGestaoDTO Mapear(Usuario u) => new()
    {
        Id = u.Id,
        Nome = u.Nome,
        Email = u.Email,
        Administrador = u.EhAdministrador,
        Ativo = u.Ativo,
        JaEntrou = u.GoogleId != null,
        AvatarUrl = u.AvatarUrl,
        DtCriacao = u.DtCriacao
    };
}
