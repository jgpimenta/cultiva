using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Application.Services.Studio;
using Cultiva.API.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cultiva.API.Controllers;

/// <summary>Cultiva Studio: workflow de produção de vídeos, da ideia à publicação.</summary>
[ApiController]
[Authorize]
[Route("[controller]")]
public class StudioController : ControllerBase
{
    private readonly StudioProducaoService _producoes;
    private readonly StudioModeloService _modelos;
    private readonly StudioTranscricaoService _transcricoes;
    private readonly StudioIaService _ia;
    private readonly StudioConfiguracaoService _config;
    private readonly ILogger<StudioController> _logger;

    public StudioController(
        StudioProducaoService producoes,
        StudioModeloService modelos,
        StudioTranscricaoService transcricoes,
        StudioIaService ia,
        StudioConfiguracaoService config,
        ILogger<StudioController> logger)
    {
        _producoes = producoes;
        _modelos = modelos;
        _transcricoes = transcricoes;
        _ia = ia;
        _config = config;
        _logger = logger;
    }

    // =========================================================================
    // VÍDEOS
    // =========================================================================

    [HttpGet("producoes")]
    [ProducesResponseType(typeof(List<StudioProducaoResumoDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar()
    {
        try { return Ok(await _producoes.ListarAsync(User.ObterUsuarioId())); }
        catch (Exception ex) { return Erro(ex, "Erro ao listar os vídeos."); }
    }

    [HttpGet("producoes/{id:guid}")]
    [ProducesResponseType(typeof(StudioProducaoDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> Obter(Guid id)
    {
        try { return Ok(await _producoes.ObterAsync(User.ObterUsuarioId(), id)); }
        catch (Exception ex) { return Erro(ex, "Erro ao obter o vídeo."); }
    }

    [HttpPost("producoes")]
    [ProducesResponseType(typeof(StudioProducaoDTO), StatusCodes.Status201Created)]
    public async Task<IActionResult> Criar([FromBody] StudioProducaoCriarDTO dto)
    {
        try { return StatusCode(StatusCodes.Status201Created, await _producoes.CriarAsync(User.ObterUsuarioId(), dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao criar o vídeo."); }
    }

    [HttpPut("producoes/{id:guid}")]
    [ProducesResponseType(typeof(StudioProducaoResumoDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] StudioProducaoAtualizarDTO dto)
    {
        try { return Ok(await _producoes.AtualizarAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao atualizar o vídeo."); }
    }

    [HttpDelete("producoes/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Excluir(Guid id)
    {
        try
        {
            await _producoes.ExcluirAsync(User.ObterUsuarioId(), id);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao excluir o vídeo."); }
    }

    // =========================================================================
    // TÍTULO, DESCRIÇÃO E CAPÍTULOS
    // =========================================================================

    [HttpPut("producoes/{id:guid}/metadados")]
    [ProducesResponseType(typeof(StudioMetadadosDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> SalvarMetadados(Guid id, [FromBody] StudioMetadadosDTO dto)
    {
        try { return Ok(await _producoes.SalvarMetadadosAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao salvar o título e a descrição."); }
    }

    /// <summary>Gera título, descrição, capítulos, tags e hashtags. Não grava: devolve uma proposta.</summary>
    [HttpPost("producoes/{id:guid}/metadados/gerar")]
    [ProducesResponseType(typeof(StudioMetadadosPropostaDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> GerarMetadados(Guid id, [FromBody] StudioMetadadosGerarDTO dto, CancellationToken ct)
    {
        try { return Ok(await _ia.GerarMetadadosAsync(User.ObterUsuarioId(), id, dto, ct)); }
        catch (Exception ex) { return Erro(ex, "Erro ao gerar o título e a descrição com IA."); }
    }

    // =========================================================================
    // ETAPAS
    // =========================================================================

    [HttpPost("producoes/{id:guid}/etapas")]
    [ProducesResponseType(typeof(StudioEtapaDTO), StatusCodes.Status201Created)]
    public async Task<IActionResult> CriarEtapa(Guid id, [FromBody] StudioEtapaCriarDTO dto)
    {
        try { return StatusCode(StatusCodes.Status201Created, await _producoes.CriarEtapaAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao criar a etapa."); }
    }

    [HttpPut("etapas/{id:guid}")]
    [ProducesResponseType(typeof(StudioEtapaDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> AtualizarEtapa(Guid id, [FromBody] StudioEtapaAtualizarDTO dto)
    {
        try { return Ok(await _producoes.AtualizarEtapaAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao salvar a etapa."); }
    }

    [HttpDelete("etapas/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ExcluirEtapa(Guid id)
    {
        try
        {
            await _producoes.ExcluirEtapaAsync(User.ObterUsuarioId(), id);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao excluir a etapa."); }
    }

    /// <summary>Preenche as variáveis do prompt com os dados do vídeo, para colar em outra IA.</summary>
    [HttpPost("etapas/{id:guid}/montar-prompt")]
    [ProducesResponseType(typeof(StudioIaTextoDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> MontarPrompt(Guid id, [FromBody] StudioIaPedidoDTO dto, CancellationToken ct)
    {
        try { return Ok(new StudioIaTextoDTO { Texto = await _ia.MontarPromptAsync(User.ObterUsuarioId(), id, dto, ct) }); }
        catch (Exception ex) { return Erro(ex, "Erro ao montar o prompt."); }
    }

    /// <summary>Executa o prompt na IA. Não grava: devolve o texto.</summary>
    [HttpPost("etapas/{id:guid}/ia")]
    [ProducesResponseType(typeof(StudioIaTextoDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> ExecutarIa(Guid id, [FromBody] StudioIaPedidoDTO dto, CancellationToken ct)
    {
        try { return Ok(new StudioIaTextoDTO { Texto = await _ia.ExecutarAsync(User.ObterUsuarioId(), id, dto, ct) }); }
        catch (Exception ex) { return Erro(ex, "Erro ao executar o prompt na IA."); }
    }

    // =========================================================================
    // TRANSCRIÇÃO DO ÁUDIO
    // =========================================================================

    [HttpGet("producoes/{id:guid}/transcricao")]
    [ProducesResponseType(typeof(StudioTranscricaoDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterTranscricao(Guid id)
    {
        try { return Ok(await _transcricoes.ObterAsync(User.ObterUsuarioId(), id)); }
        catch (Exception ex) { return Erro(ex, "Erro ao obter a transcrição."); }
    }

    /// <summary>Põe o áudio (pasta ou arquivo no PC do usuário) na fila do agente local.</summary>
    [HttpPost("producoes/{id:guid}/transcricao")]
    [ProducesResponseType(typeof(StudioTranscricaoDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> PedirTranscricao(Guid id, [FromBody] StudioTranscricaoPedirDTO dto)
    {
        try { return Ok(await _transcricoes.PedirAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao pedir a transcrição."); }
    }

    [HttpPost("producoes/{id:guid}/transcricao/cancelar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CancelarTranscricao(Guid id)
    {
        try
        {
            await _transcricoes.CancelarAsync(User.ObterUsuarioId(), id);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao cancelar a transcrição."); }
    }

    // =========================================================================
    // MODELO DO WORKFLOW E PROMPTS
    // =========================================================================

    [HttpGet("modelos")]
    [ProducesResponseType(typeof(List<StudioEtapaModeloDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarModelos()
    {
        try { return Ok(await _modelos.ListarAsync(User.ObterUsuarioId())); }
        catch (Exception ex) { return Erro(ex, "Erro ao carregar o modelo de etapas."); }
    }

    [HttpPut("modelos")]
    [ProducesResponseType(typeof(List<StudioEtapaModeloDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SalvarModelos([FromBody] List<StudioEtapaModeloDTO> lista)
    {
        try { return Ok(await _modelos.SalvarAsync(User.ObterUsuarioId(), lista)); }
        catch (Exception ex) { return Erro(ex, "Erro ao salvar o modelo de etapas."); }
    }

    [HttpPost("prompts")]
    [ProducesResponseType(typeof(StudioPromptDTO), StatusCodes.Status201Created)]
    public async Task<IActionResult> CriarPrompt([FromBody] StudioPromptSalvarDTO dto)
    {
        try { return StatusCode(StatusCodes.Status201Created, await _modelos.CriarPromptAsync(User.ObterUsuarioId(), dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao criar o prompt."); }
    }

    [HttpPut("prompts/{id:guid}")]
    [ProducesResponseType(typeof(StudioPromptDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> AtualizarPrompt(Guid id, [FromBody] StudioPromptSalvarDTO dto)
    {
        try { return Ok(await _modelos.AtualizarPromptAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao salvar o prompt."); }
    }

    [HttpDelete("prompts/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ExcluirPrompt(Guid id)
    {
        try
        {
            await _modelos.ExcluirPromptAsync(User.ObterUsuarioId(), id);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao excluir o prompt."); }
    }

    // =========================================================================
    // CONFIGURAÇÃO E AGENTE
    // =========================================================================

    [HttpGet("configuracao")]
    [ProducesResponseType(typeof(StudioConfiguracaoDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterConfiguracao()
    {
        try { return Ok(await _config.ObterAsync(User.ObterUsuarioId())); }
        catch (Exception ex) { return Erro(ex, "Erro ao obter a configuração do Studio."); }
    }

    [HttpPut("configuracao")]
    [ProducesResponseType(typeof(StudioConfiguracaoDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> AtualizarConfiguracao([FromBody] StudioConfiguracaoDTO dto)
    {
        try { return Ok(await _config.AtualizarAsync(User.ObterUsuarioId(), dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao salvar a configuração do Studio."); }
    }

    /// <summary>Gera um token novo para o agente (o anterior deixa de valer).</summary>
    [HttpPut("configuracao/prompt-metadados")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SalvarPromptMetadados([FromBody] StudioPromptMetadadosDTO dto)
    {
        try
        {
            await _config.SalvarPromptMetadadosAsync(User.ObterUsuarioId(), dto.Prompt);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao salvar o prompt padrão."); }
    }

    [HttpPost("configuracao/token")]
    [ProducesResponseType(typeof(StudioTokenDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> GerarToken()
    {
        try { return Ok(await _config.GerarTokenAsync(User.ObterUsuarioId())); }
        catch (Exception ex) { return Erro(ex, "Erro ao gerar o token do agente."); }
    }

    [HttpGet("agente/status")]
    [ProducesResponseType(typeof(StudioAgenteStatusDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> StatusAgente()
    {
        try { return Ok(await _config.StatusAgenteAsync(User.ObterUsuarioId())); }
        catch (Exception ex) { return Erro(ex, "Erro ao obter o status do agente."); }
    }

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
