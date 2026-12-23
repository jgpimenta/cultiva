using Cultiva.API.Application.DTOs.Youtube;
using Cultiva.API.Application.Services;
using Cultiva.API.Application.Services.Youtube;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Auth;
using Cultiva.API.Infrastructure.ExternalServices.Youtube;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace Cultiva.API.Controllers;

/// <summary>Módulo YouTube: um canal por projeto, indicadores dos vídeos e histórico de coletas.</summary>
[ApiController]
[Authorize]
[Route("[controller]")]
public class YoutubeController : ControllerBase
{
    private readonly YoutubeService _service;
    private readonly YoutubeProtecao _protecao;
    private readonly AcessoProjetoService _acesso;
    private readonly ILogger<YoutubeController> _logger;

    public YoutubeController(
        YoutubeService service,
        YoutubeProtecao protecao,
        AcessoProjetoService acesso,
        ILogger<YoutubeController> logger)
    {
        _service = service;
        _protecao = protecao;
        _acesso = acesso;
        _logger = logger;
    }

    private Task<FuncaoNoProjeto?> FuncaoAsync(Guid projetoId)
        => _acesso.ObterFuncaoAsync(projetoId, User.ObterUsuarioId(), User.EhAdministrador());

    private IActionResult SemAcesso(FuncaoNoProjeto? funcao)
        => funcao is null
            ? NotFound(new { message = "Projeto não encontrado." })
            : StatusCode(StatusCodes.Status403Forbidden, new { message = "Você não tem permissão para esta ação no YouTube deste projeto." });

    // ─── Conta ────────────────────────────────────────────────────────────────

    [HttpGet("conta/{projetoId:guid}")]
    [ProducesResponseType(typeof(YoutubeContaDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterConta(Guid projetoId)
    {
        var funcao = await FuncaoAsync(projetoId);
        if (funcao is null) return SemAcesso(funcao);

        var conta = await _service.ObterContaAsync(projetoId, funcao.Value);
        return conta is null ? SemAcesso(null) : Ok(conta);
    }

    /// <summary>Devolve o endereço do Google para autorizar o acesso ao canal (qualquer conta Google).</summary>
    [HttpGet("conectar/{projetoId:guid}")]
    public async Task<IActionResult> Conectar(Guid projetoId)
    {
        var funcao = await FuncaoAsync(projetoId);
        if (!YoutubeService.PodeGerenciarConta(funcao)) return SemAcesso(funcao);

        try
        {
            return Ok(new { url = _service.CriarUrlConexao(projetoId, User.ObterUsuarioId()) });
        }
        catch (YoutubeRegraException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Volta do Google depois da autorização. Redireciona para a tela do YouTube no front.</summary>
    [AllowAnonymous]
    [HttpGet("oauth/retorno")]
    public async Task<IActionResult> RetornoOAuth(
        [FromQuery] string? code, [FromQuery] string? state, [FromQuery] string? error, CancellationToken ct)
    {
        var estado = _protecao.LerEstado(state);
        var destino = (_service.Opcoes.UrlFrontend ?? "/").TrimEnd('/');

        if (estado is null)
        {
            return Redirect($"{destino}?erro={Uri.EscapeDataString("Autorização expirada ou inválida. Tente conectar de novo.")}");
        }

        var urlProjeto = $"{destino}/{estado.Value.ProjetoId}";

        if (!string.IsNullOrEmpty(error) || string.IsNullOrEmpty(code))
        {
            return Redirect($"{urlProjeto}?erro={Uri.EscapeDataString("A autorização no Google foi cancelada.")}");
        }

        // Quem iniciou ainda precisa poder gerenciar a conta do projeto
        var funcao = await _acesso.ObterFuncaoAsync(estado.Value.ProjetoId, estado.Value.UsuarioId, false);
        if (!YoutubeService.PodeGerenciarConta(funcao) && !await UsuarioEhAdministradorAsync(estado.Value.UsuarioId))
        {
            return Redirect($"{urlProjeto}?erro={Uri.EscapeDataString("Você não tem permissão para conectar o YouTube deste projeto.")}");
        }

        try
        {
            await _service.ConcluirConexaoAsync(code, estado.Value, ct);
            return Redirect($"{urlProjeto}?conectado=1");
        }
        catch (Exception ex) when (ex is YoutubeRegraException or YoutubeApiException or YoutubeAcessoRevogadoException)
        {
            _logger.LogWarning(ex, "Falha ao conectar YouTube ao projeto {ProjetoId}", estado.Value.ProjetoId);
            return Redirect($"{urlProjeto}?erro={Uri.EscapeDataString(ex.Message)}");
        }
    }

    [HttpDelete("conta/{projetoId:guid}")]
    public async Task<IActionResult> Desconectar(Guid projetoId, CancellationToken ct)
    {
        var funcao = await FuncaoAsync(projetoId);
        if (!YoutubeService.PodeGerenciarConta(funcao)) return SemAcesso(funcao);

        try
        {
            await _service.DesconectarAsync(projetoId, ct);
            return NoContent();
        }
        catch (YoutubeRegraException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // ─── Sincronização ────────────────────────────────────────────────────────

    /// <summary>
    /// Busca os dados atualizados no YouTube. Recusa (409) se a última busca foi há menos de 1 hora.
    /// </summary>
    [HttpPost("atualizar/{projetoId:guid}")]
    [ProducesResponseType(typeof(YoutubeSincronizacaoResultadoDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Atualizar(Guid projetoId, CancellationToken ct)
    {
        var funcao = await FuncaoAsync(projetoId);
        if (!YoutubeService.PodeAtualizar(funcao)) return SemAcesso(funcao);

        try
        {
            return Ok(await _service.SincronizarAsync(projetoId, User.ObterUsuarioId(), ct));
        }
        catch (YoutubeSincronizacaoRecenteException ex)
        {
            return Conflict(new { message = ex.Message, dtUltimaSincronizacao = ex.DtUltima });
        }
        catch (YoutubeAcessoRevogadoException ex)
        {
            return BadRequest(new { message = ex.Message, reconectar = true });
        }
        catch (YoutubeRegraException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (YoutubeApiException ex)
        {
            _logger.LogError(ex, "Erro da API do YouTube ao sincronizar o projeto {ProjetoId}", projetoId);
            return StatusCode(StatusCodes.Status502BadGateway, new { message = $"O YouTube recusou a consulta: {ex.Message}" });
        }
    }

    // ─── Vídeos ───────────────────────────────────────────────────────────────

    /// <summary>Vídeos com os indicadores da última coleta. tipo: "shorts", "longos" ou vazio (todos).</summary>
    [HttpGet("videos/{projetoId:guid}")]
    [ProducesResponseType(typeof(List<YoutubeVideoDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarVideos(Guid projetoId, [FromQuery] string? tipo)
    {
        var funcao = await FuncaoAsync(projetoId);
        if (funcao is null) return SemAcesso(funcao);

        return Ok(await _service.ListarVideosAsync(projetoId, FiltroShorts(tipo)));
    }

    /// <summary>
    /// As últimas coletas (3 por padrão, até 10) de todos os vídeos, um item por coleta.
    /// tipo: "shorts", "longos" ou vazio (todos).
    /// </summary>
    [HttpGet("videos/{projetoId:guid}/coletas")]
    [ProducesResponseType(typeof(List<YoutubeVideoDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UltimasColetas(Guid projetoId, [FromQuery] string? tipo, [FromQuery] int quantidade = 3)
    {
        var funcao = await FuncaoAsync(projetoId);
        if (funcao is null) return SemAcesso(funcao);

        return Ok(await _service.UltimasColetasAsync(projetoId, FiltroShorts(tipo), Math.Clamp(quantidade, 1, 10)));
    }

    /// <summary>Histórico de coletas de um vídeo.</summary>
    [HttpGet("videos/{projetoId:guid}/{videoId:guid}/historico")]
    [ProducesResponseType(typeof(List<YoutubeVideoDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Historico(Guid projetoId, Guid videoId)
    {
        var funcao = await FuncaoAsync(projetoId);
        if (funcao is null) return SemAcesso(funcao);

        var historico = await _service.HistoricoAsync(projetoId, videoId);
        return historico is null ? NotFound(new { message = "Vídeo não encontrado." }) : Ok(historico);
    }

    private static bool? FiltroShorts(string? tipo) => tipo?.ToLowerInvariant() switch
    {
        "shorts" => true,
        "longos" => false,
        _ => null
    };

    private async Task<bool> UsuarioEhAdministradorAsync(Guid usuarioId)
    {
        var db = HttpContext.RequestServices.GetRequiredService<CultivaDbContext>();
        return await db.Usuarios.AnyAsync(u => u.Id == usuarioId && u.Ativo && u.TipoUsuario == TipoUsuario.Administrador);
    }
}
