using Azure.Core;
using Cultiva.API.Application.DTOs.Auth;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Auth;
using Cultiva.API.Infrastructure.Data.Context;
using Google.Apis.Auth;
using Microsoft.EntityFrameworkCore;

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

