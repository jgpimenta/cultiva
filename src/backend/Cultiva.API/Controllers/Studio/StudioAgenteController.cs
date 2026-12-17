using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Application.Services.Studio;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cultiva.API.Controllers;

/// <summary>
/// Endpoints usados só pelo agente local do Studio (no PC do usuário).
/// Autenticação pelo cabeçalho X-Studio-Token, gerado em Studio > Configuração.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("studio-agente")]
public class StudioAgenteController : ControllerBase
{
    public const string CabecalhoToken = "X-Studio-Token";

    private readonly StudioConfiguracaoService _config;
    private readonly StudioTarefaService _tarefas;
    private readonly StudioGravacaoService _gravacoes;
    private readonly ILogger<StudioAgenteController> _logger;

    public StudioAgenteController(
        StudioConfiguracaoService config,
        StudioTarefaService tarefas,
        StudioGravacaoService gravacoes,
        ILogger<StudioAgenteController> logger)
    {
        _config = config;
        _tarefas = tarefas;
        _gravacoes = gravacoes;
        _logger = logger;
    }

    /// <summary>Sinal de vida. Na partida do agente, devolve à fila o que ficou em execução.</summary>
    [HttpPost("sinal")]
    public async Task<IActionResult> Sinal([FromBody] AgenteSinalDTO dto, [FromQuery] bool partida = false)
    {
        try
        {
            var c = await _config.AutenticarAgenteAsync(Token, dto);
            var devolvidas = partida ? await _tarefas.DevolverEmExecucaoAsync(c.UsuarioId) : 0;
            return Ok(new { ok = true, devolvidas });
        }
        catch (Exception ex) { return Erro(ex, "Erro ao registrar o sinal do agente."); }
    }

    [HttpGet("proxima-tarefa")]
    [ProducesResponseType(typeof(AgenteTarefaDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ProximaTarefa()
    {
        try
        {
            var c = await _config.AutenticarAgenteAsync(Token);
            var t = await _tarefas.ProximaAsync(c.UsuarioId);
            return t is null ? NoContent() : Ok(t);
        }
        catch (Exception ex) { return Erro(ex, "Erro ao buscar a próxima tarefa."); }
    }

    /// <summary>Devolve { continuar: false } se o usuário cancelou a tarefa.</summary>
    [HttpPost("tarefas/{id:guid}/progresso")]
    public async Task<IActionResult> Progresso(Guid id, [FromBody] AgenteProgressoDTO dto)
    {
        try
        {
            var c = await _config.AutenticarAgenteAsync(Token);
            return Ok(new { continuar = await _tarefas.ProgressoAsync(c.UsuarioId, id, dto) });
        }
        catch (Exception ex) { return Erro(ex, "Erro ao registrar o progresso."); }
    }

    [HttpPost("tarefas/{id:guid}/concluir")]
    public async Task<IActionResult> Concluir(Guid id, [FromBody] AgenteConcluirDTO dto)
    {
        try
        {
            var c = await _config.AutenticarAgenteAsync(Token);
            await _tarefas.ConcluirAsync(c.UsuarioId, id, dto);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao concluir a tarefa."); }
    }

    [HttpPost("gravacoes/{id:guid}/clipes")]
    [ProducesResponseType(typeof(List<AgenteClipeRegistradoDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RegistrarClipes(Guid id, [FromBody] List<AgenteClipeDTO> arquivos)
    {
        try
        {
            var c = await _config.AutenticarAgenteAsync(Token);
            return Ok(await _gravacoes.RegistrarClipesAsync(c.UsuarioId, id, arquivos));
        }
        catch (Exception ex) { return Erro(ex, "Erro ao registrar os clipes."); }
    }

    [HttpPost("clipes/{id:guid}/transcricao")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Transcricao(Guid id, [FromBody] AgenteTranscricaoDTO dto)
    {
        try
        {
            var c = await _config.AutenticarAgenteAsync(Token);
            await _gravacoes.SalvarTranscricaoAsync(c.UsuarioId, id, dto);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao salvar a transcrição."); }
    }

    private string? Token => Request.Headers[CabecalhoToken].FirstOrDefault();

    private IActionResult Erro(Exception ex, string mensagemPadrao) => ex switch
    {
        UnauthorizedAccessException => Unauthorized(new { message = ex.Message }),
        ArgumentException when ex.Message.Contains("não encontrad") => NotFound(new { message = ex.Message }),
        ArgumentException or InvalidOperationException => BadRequest(new { message = ex.Message }),
        _ => Erro500(ex, mensagemPadrao)
    };

    private ObjectResult Erro500(Exception ex, string mensagemPadrao)
    {
        _logger.LogError(ex, mensagemPadrao);
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = mensagemPadrao });
    }
}
