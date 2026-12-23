using System.Security.Cryptography;
using System.Text;
using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Domain.Entities.Studio;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>Preferências do Studio e token do agente local.</summary>
public class StudioConfiguracaoService
{
    /// <summary>Sem sinal há mais que isso = agente desligado.</summary>
    public static readonly TimeSpan JanelaConectado = TimeSpan.FromSeconds(45);

    public const string InstrucoesPadrao = """
        - Canal brasileiro de YouTube sobre lugares, história e curiosidades.
        - Tom de conversa, leve e bem-humorado, como quem mostra um lugar para um amigo.
        - Frases curtas e palavras simples, em português do Brasil.
        - Curiosidade e contraste no começo; nada de "olá, pessoal".
        - Não inventar datas, nomes nem fatos. Na dúvida, escrever [CONFERIR: ...].
        """;

    private readonly CultivaDbContext _context;

    public StudioConfiguracaoService(CultivaDbContext context) => _context = context;

    public async Task<StudioConfiguracaoDTO> ObterAsync(Guid usuarioId)
    {
        var c = await ObterOuCriarAsync(usuarioId);
        return Mapear(c);
    }

    public async Task<StudioConfiguracaoDTO> AtualizarAsync(Guid usuarioId, StudioConfiguracaoDTO dto)
    {
        var c = await ObterOuCriarAsync(usuarioId);
        c.InstrucoesCanal = Limpar(dto.InstrucoesCanal);
        c.RodapeDescricao = Limpar(dto.RodapeDescricao);
        c.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return Mapear(c);
    }

    /// <summary>Separado das outras preferências: é editado na etapa do vídeo, não na tela de configuração.</summary>
    public async Task SalvarPromptMetadadosAsync(Guid usuarioId, string? prompt)
    {
        var c = await ObterOuCriarAsync(usuarioId);
        c.PromptMetadados = Limpar(prompt);
        c.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    /// <summary>Gera um token novo (o anterior deixa de valer). Só é mostrado agora.</summary>
    public async Task<StudioTokenDTO> GerarTokenAsync(Guid usuarioId)
    {
        var c = await ObterOuCriarAsync(usuarioId);
        var token = "cvs_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
        c.AgenteTokenHash = Hash(token);
        c.AgenteTokenGeradoEm = DateTime.UtcNow;
        c.AgenteUltimoSinal = null;
        c.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return new StudioTokenDTO { Token = token };
    }

    public async Task<StudioAgenteStatusDTO> StatusAgenteAsync(Guid usuarioId)
    {
        var c = await _context.StudioConfiguracoes.AsNoTracking().FirstOrDefaultAsync(x => x.UsuarioId == usuarioId);
        return c is null ? new StudioAgenteStatusDTO() : MapearAgente(c);
    }

    /// <summary>Autentica o agente pelo token. Também registra o sinal de vida.</summary>
    public async Task<StudioConfiguracao> AutenticarAgenteAsync(string? token, AgenteSinalDTO? sinal = null)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new UnauthorizedAccessException("Token do agente não informado.");

        var hash = Hash(token.Trim());
        var c = await _context.StudioConfiguracoes.FirstOrDefaultAsync(x => x.AgenteTokenHash == hash)
            ?? throw new UnauthorizedAccessException("Token do agente inválido. Gere um novo em Studio > Configuração.");

        c.AgenteUltimoSinal = DateTime.UtcNow;
        if (sinal is not null)
        {
            if (!string.IsNullOrWhiteSpace(sinal.NomeMaquina)) c.AgenteNomeMaquina = Cortar(sinal.NomeMaquina, 100);
            if (!string.IsNullOrWhiteSpace(sinal.Versao)) c.AgenteVersao = Cortar(sinal.Versao, 20);
        }
        await _context.SaveChangesAsync();
        return c;
    }

    public async Task<StudioConfiguracao> ObterOuCriarAsync(Guid usuarioId)
    {
        var c = await _context.StudioConfiguracoes.FirstOrDefaultAsync(x => x.UsuarioId == usuarioId);
        if (c is not null) return c;

        c = new StudioConfiguracao { UsuarioId = usuarioId, DtCriacao = DateTime.UtcNow, Ativo = true };
        _context.StudioConfiguracoes.Add(c);
        await _context.SaveChangesAsync();
        return c;
    }

    private static StudioConfiguracaoDTO Mapear(StudioConfiguracao c) => new()
    {
        InstrucoesCanal = c.InstrucoesCanal,
        RodapeDescricao = c.RodapeDescricao,
        InstrucoesPadrao = InstrucoesPadrao,
        AgenteTemToken = c.AgenteTokenHash is not null,
        AgenteTokenGeradoEm = c.AgenteTokenGeradoEm,
        Agente = MapearAgente(c)
    };

    private static StudioAgenteStatusDTO MapearAgente(StudioConfiguracao c) => new()
    {
        Conectado = c.AgenteUltimoSinal is { } s && DateTime.UtcNow - s < JanelaConectado,
        UltimoSinal = c.AgenteUltimoSinal,
        NomeMaquina = c.AgenteNomeMaquina,
        Versao = c.AgenteVersao
    };

    /// <summary>Texto vazio vira null.</summary>
    public static string? Limpar(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Cortar(string s, int max) => s.Length <= max ? s.Trim() : s[..max].Trim();
}
