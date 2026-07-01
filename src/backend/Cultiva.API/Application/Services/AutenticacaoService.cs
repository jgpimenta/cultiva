using Cultiva.API.Application.DTOs.Auth;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Auth;
using Cultiva.API.Infrastructure.Data.Context;
using Google.Apis.Auth;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services;

public class AutenticacaoService
{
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

    public async Task<AutenticacaoResponseDTO> LoginComGoogleAsync(string googleIdToken)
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
            .FirstOrDefaultAsync(u => u.GoogleId == payload.Subject || u.Email == payload.Email);

        // ETAPA 3: Rejeitar contas desativadas explicitamente.
        if (usuario is not null && !usuario.Ativo)
        {
            _logger.LogWarning(
                "Tentativa de login de usuário desativado: {Email}", payload.Email);
            throw new UnauthorizedAccessException("Conta desativada. Entre em contato com o administrador.");
        }

        // ETAPA 4: Criar conta no primeiro acesso.
        bool primeiroAcesso = usuario is null;
        if (primeiroAcesso)
        {
            _logger.LogInformation("Primeiro acesso de {Email}. Criando conta.", payload.Email);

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
                TipoUsuario = TipoUsuario.Visualizador,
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
        var token = _jwtTokenService.GerarToken(usuario.Id, usuario.Email, usuario.Nome, usuario.TipoUsuario);

        var expiracao = _jwtTokenService.CalcularExpiracao();

        return new AutenticacaoResponseDTO
        {
            Token = token,
            Expiracao = expiracao,
            Usuario = new UsuarioAutenticadoDTO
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
    public async Task<AutenticacaoResponseDTO> LoginComExternoAsync(ExternoLoginRequestDto request)
    {
        bool usuarioexiste = false;
        bool usuarioativo = false;
        bool usuariosenhacorreta = false;

        var usuario = await _context.Usuarios.IgnoreQueryFilters().Include(u => u.Empresa).FirstOrDefaultAsync(u => u.Email == request.Email);

        // ETAPA 2: Rejeitar contas desativadas explicitamente.
        if (usuario is not null)
        {
            usuarioexiste = true;
            if (usuario.Ativo) usuarioativo = true;
            if (BCrypt.Net.BCrypt.Verify(request.Password, usuario.PasswordHash)) // Exemplo com BCrypt.Net
            {
                usuariosenhacorreta = true;
            }
        }

        // ETAPA 3: Criar conta no primeiro acesso.
        if (!usuarioexiste)
        {
            _logger.LogInformation("Primeiro acesso de {Email}. Criando conta.", request.Email);

            usuario = new Usuario
            {
                Nome = request.Nome,
                NomeSocial = string.Empty,
                Email = request.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                CPF = string.Empty,
                TipoUsuario = TipoUsuario.Visualizador,
                IsLoginExterno = false,
                Genero = Genero.PrefiroNaoInformar
            };

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Novo usuário local registrado: {Email}", usuario.Email);

            var token = _jwtTokenService.GerarToken(usuario.Id, usuario.Email, usuario.Nome, usuario.TipoUsuario);
            return new AutenticacaoResponseDTO { Token = token };
        }
        else
        {
            if (!usuarioativo)
            {
                _logger.LogWarning("Tentativa de login de usuário desativado: {Email}", request.Email);
                throw new UnauthorizedAccessException("Conta desativada. Entre em contato com o administrador.");
            };

            if(!usuariosenhacorreta)
            {
                _logger.LogWarning("Tentativa de login com senha inválida para: {Email}", request.Email);
                throw new UnauthorizedAccessException("Senha inválida.");
            }
            else
            {
                await _context.SaveChangesAsync();

                var token = _jwtTokenService.GerarToken(usuario.Id, usuario.Email, usuario.Nome, usuario.TipoUsuario);
                var expiracao = _jwtTokenService.CalcularExpiracao();
                return new AutenticacaoResponseDTO
                {
                    Token = token,
                    Expiracao = expiracao,
                    Usuario = new UsuarioAutenticadoDTO
                    {
                        Id = usuario.Id,
                        Nome = usuario.Nome,
                        NomeSocial = string.IsNullOrEmpty(usuario.NomeSocial) ? null : usuario.NomeSocial,
                        Email = usuario.Email,
                        TipoUsuario = usuario.TipoUsuario.ToString(),
                        AvatarUrl = usuario.AvatarUrl,
                        PrecisaCompletarPerfil = true
                    }
                };
            }
        }
    }


    // --- NOVO MÉTODO para Registro de Usuário Local ---
    public async Task<AutenticacaoResponseDTO> RegistroUsuarioAsync(ExternoLoginRequestDto request)
    {
        // 1. Verificar se o usuário já existe
        var existingUser = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == request.Email);
        if (existingUser != null)
        {
            _logger.LogWarning("Tentativa de registro com e-mail já existente: {Email}", request.Email);
            throw new UnauthorizedAccessException("Tentativa de registro com e-mail já existente.");
        }

        // 2. Hash da senha (MUITO IMPORTANTE!)
        // Use uma biblioteca de hashing de senhas segura, como BCrypt.Net ou ASP.NET Core Identity's PasswordHasher
        // Por simplicidade, vou usar um placeholder, mas você DEVE implementar um hashing seguro.
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        // 3. Criar novo usuário
        var usuario = new Usuario
        {
            Nome = request.Nome,
            Email = request.Email,
            PasswordHash = passwordHash,
            TipoUsuario = TipoUsuario.Visualizador,
            CPF = string.Empty, // Role padrão para novos registros
            Genero = Genero.PrefiroNaoInformar,
            IsLoginExterno = false // Indica que o login é local (não externo)
        };

        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Novo usuário local registrado: {Email}", usuario.Email);

        var token = _jwtTokenService.GerarToken(usuario.Id, usuario.Email, usuario.Nome, usuario.TipoUsuario);
        return new AutenticacaoResponseDTO { Token = token };
    }

    // --- NOVO MÉTODO para Login de Usuário Local ---
    public async Task<AutenticacaoResponseDTO> OutrosLoginAsync(ExternoLoginRequestDto request)
    {
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == request.Email);

        if (usuario == null || usuario.IsLoginExterno)
        {
            _logger.LogWarning("Tentativa de login externo para e-mail não encontrado ou externo: {Email}", request.Email);
            throw new UnauthorizedAccessException("E-mail não encontrado");
        }

        // 1. Verificar a senha (MUITO IMPORTANTE!)
        // Use a mesma biblioteca de hashing para verificar a senha
        if (!BCrypt.Net.BCrypt.Verify(request.Password, usuario.PasswordHash)) // Exemplo com BCrypt.Net
        {
            _logger.LogWarning("Tentativa de login local com senha inválida para: {Email}", request.Email);
            throw new UnauthorizedAccessException("Senha inválida");
        }

        var token = _jwtTokenService.GerarToken(usuario.Id, usuario.Email, usuario.Nome, usuario.TipoUsuario);
        return new AutenticacaoResponseDTO { Token = token };
    }
}
