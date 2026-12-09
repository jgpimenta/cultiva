using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Auth;
using Cultiva.API.Infrastructure.Data.Context;
using Google.Apis.Auth;
using Microsoft.EntityFrameworkCore;


namespace Cultiva.API.Application.Services;

public class AutenticacaoService
{
    /// <summary>Mensagem mostrada a quem tenta entrar com um e-mail que não está na base.</summary>
    public const string MensagemNaoCadastrado =
        "Seu e-mail não está cadastrado no Cultiva. Peça acesso ao administrador.";

    private const string MensagemDesativado =
        "Seu acesso ao Cultiva está desativado. Entre em contato com o administrador.";

    private readonly CultivaDbContext _context;
    private readonly JwtTokenService _jwtTokenService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AutenticacaoService> _logger;

    public AutenticacaoService(
        CultivaDbContext context,
        JwtTokenService jwtTokenService,
        IConfiguration configuration,
        ILogger<AutenticacaoService> logger)
    {
        _context = context;
        _jwtTokenService = jwtTokenService;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Cadastra um usuário com e-mail e senha. Só o administrador chama este método
    /// (o endpoint exige o perfil Administrador); por isso ele não devolve token.
    /// </summary>
    public async Task<Guid> NovoUsuarioAsync(string nome, string cpf, string email, string whatsapp, string senha)
    {
        var emailNormalizado = NormalizarEmail(email);

        var usuarioExiste = await _context.Usuarios
            .IgnoreQueryFilters()
            .AnyAsync(u => u.Email == emailNormalizado || (cpf != "" && u.CPF == cpf));
        if (usuarioExiste)
        {
            _logger.LogWarning("Tentativa de registro com e-mail ou cpf já existente: {Email}", emailNormalizado);
            throw new ArgumentException("Já existe um usuário com este e-mail ou CPF.");
        }

        var usuario = new Usuario
        {
            Nome = nome,
            CPF = cpf,
            Email = emailNormalizado,
            Whatsapp = whatsapp,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(senha),
            EmailConfirmado = false,
            TipoUsuario = TipoUsuario.Colaborador,
            UsuarioGoogle = false
        };

        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Novo usuário (e-mail e senha) cadastrado: {Email}", usuario.Email);
        return usuario.Id;
    }

    /// <summary>
    /// Login com o Google. Só entra quem já está cadastrado e ativo na tabela de usuários:
    /// o primeiro acesso não cria mais a conta sozinho.
    /// </summary>
    public async Task<string> LoginGoogleAsync(string googleIdToken)
    {
        // ETAPA 1: Validar o token com os servidores do Google
        // (assinatura e se foi emitido para o nosso Client ID).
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

        if (!payload.EmailVerified)
        {
            _logger.LogWarning("Login Google com e-mail não verificado: {Email}", payload.Email);
            throw new UnauthorizedAccessException("O e-mail desta conta Google não está verificado.");
        }

        var email = NormalizarEmail(payload.Email);

        // ETAPA 2: Buscar o usuário pelo GoogleId ou pelo e-mail cadastrado pelo administrador.
        // IgnoreQueryFilters() encontra também os desativados, para dar a mensagem certa.
        var usuario = await _context.Usuarios
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.GoogleId == payload.Subject || u.Email == email);

        // ETAPA 3: E-mail fora da base → acesso negado (não cria conta).
        if (usuario is null)
        {
            _logger.LogWarning("Login negado: e-mail não cadastrado {Email}", email);
            throw new UnauthorizedAccessException(MensagemNaoCadastrado);
        }

        // ETAPA 4: Conta desativada pelo administrador.
        if (!usuario.Ativo)
        {
            _logger.LogWarning("Login negado: usuário desativado {Email}", email);
            throw new UnauthorizedAccessException(MensagemDesativado);
        }

        // ETAPA 5: No primeiro login, vincula a conta Google ao cadastro
        // e atualiza o nome (se o administrador não informou) e a foto.
        bool houveAlteracao = false;

        if (string.IsNullOrEmpty(usuario.GoogleId))
        {
            usuario.AssociarGoogleId(payload.Subject);
            usuario.ConfirmarEmail();
            houveAlteracao = true;
        }

        if (string.IsNullOrWhiteSpace(usuario.Nome) && !string.IsNullOrWhiteSpace(payload.Name))
        {
            usuario.Nome = payload.Name;
            houveAlteracao = true;
        }

        if (usuario.AvatarUrl != payload.Picture)
        {
            usuario.AtualizarAvatar(payload.Picture);
            houveAlteracao = true;
        }

        if (houveAlteracao)
        {
            usuario.DtAtualizacao = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        _logger.LogInformation("Login Google de {Email}", email);
        return _jwtTokenService.GerarToken(usuario);
    }

    /// <summary>Login com e-mail (ou CPF) e senha, para usuários que têm senha cadastrada.</summary>
    public async Task<string> LoginUsuarioAsync(string cpf, string email, string senha)
    {
        var emailNormalizado = NormalizarEmail(email);

        var usuario = await _context.Usuarios
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == emailNormalizado || (cpf != "" && u.CPF == cpf));

        if (usuario is null || string.IsNullOrEmpty(usuario.PasswordHash))
        {
            _logger.LogWarning("Login com senha negado: e-mail não cadastrado ou sem senha {Email}", emailNormalizado);
            throw new UnauthorizedAccessException(MensagemNaoCadastrado);
        }

        if (!usuario.Ativo)
        {
            throw new UnauthorizedAccessException(MensagemDesativado);
        }

        if (!BCrypt.Net.BCrypt.Verify(senha, usuario.PasswordHash))
        {
            _logger.LogWarning("Tentativa de login local com senha inválida para: {Email}", emailNormalizado);
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");
        }

        return _jwtTokenService.GerarToken(usuario);
    }

    /// <summary>
    /// Logoff completo: aumenta a versão dos tokens do usuário, então o token atual
    /// (e qualquer outro emitido antes, em outros navegadores) deixa de valer na hora.
    /// </summary>
    public async Task LogoutAsync(Guid usuarioId)
    {
        var usuario = await _context.Usuarios
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == usuarioId);

        if (usuario is null)
        {
            return;
        }

        usuario.InvalidarTokens();
        usuario.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Logoff de {Email}", usuario.Email);
    }

    public static string NormalizarEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();
}
