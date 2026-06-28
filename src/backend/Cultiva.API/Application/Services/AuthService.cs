using Cultiva.API.Application.DTOs.Auth;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Auth;
using Cultiva.API.Infrastructure.Data.Context;
using Google.Apis.Auth;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services;

public class AuthService
{
    private readonly CultivaDbContext _context;
    private readonly JwtTokenService _jwtTokenService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        CultivaDbContext context,
        JwtTokenService jwtTokenService,
        IConfiguration configuration,
        ILogger<AuthService> logger)
    {
        _context = context;
        _jwtTokenService = jwtTokenService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<AuthResponseDto> LoginComGoogleAsync(string googleIdToken)
    {
        // ETAPA 1: Validar o token com os servidores do Google.
        // O Google.Apis.Auth faz isso automaticamente verificando a assinatura
        // criptográfica do token e confirmando que foi emitido para o seu Client ID.
        GoogleJsonWebSignature.Payload payload;
        try
        {
            var configuracoes = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { _configuration["Google:ClientId"] }
            };
            payload = await GoogleJsonWebSignature.ValidateAsync(googleIdToken, configuracoes);
        }
        catch (InvalidJwtException ex)
        {
            _logger.LogWarning("Token Google inválido ou expirado: {Mensagem}", ex.Message);
            throw new UnauthorizedAccessException("Token do Google inválido ou expirado.");
        }

        // ETAPA 2: Buscar o usuário no banco.
        // Usamos IgnoreQueryFilters() para encontrar também usuários desativados.
        // Sem isso, o HasQueryFilter(u => u.Ativo) ignoraria usuários inativos
        // e o sistema criaria uma conta duplicada em vez de rejeitar o acesso.
        var usuario = await _context.Usuarios
            .IgnoreQueryFilters()
            .Include(u => u.Empresa)
            .FirstOrDefaultAsync(u =>
                u.GoogleId == payload.Subject ||
                u.Email == payload.Email);

        // ETAPA 3: Rejeitar contas desativadas explicitamente.
        if (usuario is not null && !usuario.Ativo)
        {
            _logger.LogWarning(
                "Tentativa de login de usuário desativado: {Email}", payload.Email);
            throw new UnauthorizedAccessException(
                "Conta desativada. Entre em contato com o administrador.");
        }

        // ETAPA 4: Criar conta no primeiro acesso.
        bool primeiroAcesso = usuario is null;
        if (primeiroAcesso)
        {
            _logger.LogInformation(
                "Primeiro acesso de {Email}. Criando conta.", payload.Email);

            usuario = new Usuario
            {
                // Nome vem do Google; o usuário pode alterar depois
                Nome = payload.Name ?? payload.GivenName ?? payload.Email,
                NomeSocial = string.Empty,
                Email = payload.Email,
                // GoogleId vincula permanentemente esta conta ao perfil Google
                GoogleId = payload.Subject,
                AvatarUrl = payload.Picture,
                // CPF vazio — preenchido pelo usuário ao completar o perfil
                CPF = string.Empty,
                // Role padrão para novos usuários
                TipoUsuario = TipoUsuario.Produtor,
                Genero = Genero.PrefiroNaoInformar
            };

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();
        }
        else
        {
            // ETAPA 5: Atualizar o GoogleId se o usuário entrou antes por email
            // e agora está usando o Google pela primeira vez, e atualizar o avatar
            // se a foto do perfil Google mudou.
            bool houve_alteracao = false;

            if (string.IsNullOrEmpty(usuario!.GoogleId))
            {
                usuario.GoogleId = payload.Subject;
                houve_alteracao = true;
            }

            if (usuario.AvatarUrl != payload.Picture)
            {
                usuario.AvatarUrl = payload.Picture;
                houve_alteracao = true;
            }

            if (houve_alteracao)
            {
                usuario.DtAtualizacao = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }

        // ETAPA 6: Gerar o JWT da aplicação Cultiva.
        var token = _jwtTokenService.GerarToken(
            usuario.Id, usuario.Email, usuario.Nome, usuario.TipoUsuario);

        var expiracao = _jwtTokenService.CalcularExpiracao();

        return new AuthResponseDto
        {
            Token = token,
            Expiracao = expiracao,
            Usuario = new UsuarioAutenticadoDto
            {
                Id = usuario.Id,
                Nome = usuario.Nome,
                NomeSocial = string.IsNullOrEmpty(usuario.NomeSocial)
                    ? null : usuario.NomeSocial,
                Email = usuario.Email,
                TipoUsuario = usuario.TipoUsuario.ToString(),
                AvatarUrl = usuario.AvatarUrl,
                // Se CPF ainda não foi preenchido, sinaliza para o frontend
                PrecisaCompletarPerfil = string.IsNullOrEmpty(usuario.CPF)
            }
        };
    }
}
