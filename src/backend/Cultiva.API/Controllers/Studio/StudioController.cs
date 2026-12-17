using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Application.Services.Studio;
using Cultiva.API.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cultiva.API.Controllers;

/// <summary>Cultiva Studio: ideias e vídeos (longos e shorts).</summary>
[ApiController]
[Authorize]
[Route("[controller]")]
public class StudioController : ControllerBase
{
    private readonly StudioIdeiaService _ideias;
    private readonly StudioVideoService _videos;
    private readonly StudioIaService _ia;
    private readonly StudioConfiguracaoService _config;
    private readonly StudioGravacaoService _gravacoes;
    private readonly StudioSequenciaService _sequencia;
    private readonly StudioTarefaService _tarefas;
    private readonly ILogger<StudioController> _logger;

    public StudioController(
        StudioIdeiaService ideias,
        StudioVideoService videos,
        StudioIaService ia,
        StudioConfiguracaoService config,
        StudioGravacaoService gravacoes,
        StudioSequenciaService sequencia,
        StudioTarefaService tarefas,
        ILogger<StudioController> logger)
    {
        _ideias = ideias;
        _videos = videos;
        _ia = ia;
        _config = config;
        _gravacoes = gravacoes;
        _sequencia = sequencia;
        _tarefas = tarefas;
        _logger = logger;
    }

    // =========================================================================
    // IDEIAS
    // =========================================================================

    [HttpGet("ideias")]
    [ProducesResponseType(typeof(List<StudioIdeiaResponseDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarIdeias()
    {
        try { return Ok(await _ideias.ListarAsync(User.ObterUsuarioId())); }
        catch (Exception ex) { return Erro(ex, "Erro ao listar ideias."); }
    }

    [HttpGet("ideias/{id:guid}")]
    [ProducesResponseType(typeof(StudioIdeiaResponseDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterIdeia(Guid id)
    {
        try { return Ok(await _ideias.ObterAsync(User.ObterUsuarioId(), id)); }
        catch (Exception ex) { return Erro(ex, "Erro ao obter a ideia."); }
    }

    [HttpPost("ideias")]
    [ProducesResponseType(typeof(StudioIdeiaResponseDTO), StatusCodes.Status201Created)]
    public async Task<IActionResult> CriarIdeia([FromBody] StudioIdeiaRequestDTO dto)
    {
        try
        {
            var ideia = await _ideias.CriarAsync(User.ObterUsuarioId(), dto);
            return StatusCode(StatusCodes.Status201Created, ideia);
        }
        catch (Exception ex) { return Erro(ex, "Erro ao criar a ideia."); }
    }

    [HttpPut("ideias/{id:guid}")]
    [ProducesResponseType(typeof(StudioIdeiaResponseDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> AtualizarIdeia(Guid id, [FromBody] StudioIdeiaRequestDTO dto)
    {
        try { return Ok(await _ideias.AtualizarAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao atualizar a ideia."); }
    }

    [HttpPut("ideias/{id:guid}/status")]
    [ProducesResponseType(typeof(StudioIdeiaResponseDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> AlterarStatusIdeia(Guid id, [FromBody] StudioIdeiaStatusDTO dto)
    {
        try { return Ok(await _ideias.AlterarStatusAsync(User.ObterUsuarioId(), id, dto.Status)); }
        catch (Exception ex) { return Erro(ex, "Erro ao mudar o status da ideia."); }
    }

    [HttpDelete("ideias/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ExcluirIdeia(Guid id)
    {
        try
        {
            await _ideias.ExcluirAsync(User.ObterUsuarioId(), id);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao excluir a ideia."); }
    }

    // =========================================================================
    // VÍDEOS
    // =========================================================================

    [HttpPost("ideias/{ideiaId:guid}/videos")]
    [ProducesResponseType(typeof(StudioVideoResponseDTO), StatusCodes.Status201Created)]
    public async Task<IActionResult> CriarVideo(Guid ideiaId, [FromBody] StudioVideoCriarDTO dto)
    {
        try
        {
            var video = await _videos.CriarAsync(User.ObterUsuarioId(), ideiaId, dto);
            return StatusCode(StatusCodes.Status201Created, video);
        }
        catch (Exception ex) { return Erro(ex, "Erro ao criar o vídeo."); }
    }

    [HttpGet("videos/{id:guid}")]
    [ProducesResponseType(typeof(StudioVideoResponseDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterVideo(Guid id)
    {
        try { return Ok(await _videos.ObterAsync(User.ObterUsuarioId(), id)); }
        catch (Exception ex) { return Erro(ex, "Erro ao obter o vídeo."); }
    }

    [HttpPut("videos/{id:guid}")]
    [ProducesResponseType(typeof(StudioVideoResponseDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> AtualizarVideo(Guid id, [FromBody] StudioVideoAtualizarDTO dto)
    {
        try { return Ok(await _videos.AtualizarAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao atualizar o vídeo."); }
    }

    [HttpDelete("videos/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ExcluirVideo(Guid id)
    {
        try
        {
            await _videos.ExcluirAsync(User.ObterUsuarioId(), id);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao excluir o vídeo."); }
    }

    // =========================================================================
    // ROTEIRO COM IA
    // =========================================================================

    /// <summary>Gera blocos do roteiro. Não grava: devolve uma proposta.</summary>
    [HttpPost("videos/{id:guid}/roteiro/gerar")]
    [ProducesResponseType(typeof(StudioRoteiroPropostaDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> GerarRoteiro(Guid id, [FromBody] StudioRoteiroGerarDTO dto, CancellationToken ct)
    {
        try { return Ok(await _ia.GerarRoteiroAsync(User.ObterUsuarioId(), id, dto, ct)); }
        catch (Exception ex) { return Erro(ex, "Erro ao gerar o roteiro com IA."); }
    }

    /// <summary>Revisa o texto escrito. Não grava: devolve uma proposta.</summary>
    [HttpPost("videos/{id:guid}/roteiro/revisar")]
    [ProducesResponseType(typeof(StudioRoteiroRevisaoDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> RevisarRoteiro(Guid id, [FromBody] StudioRoteiroGerarDTO dto, CancellationToken ct)
    {
        try { return Ok(await _ia.RevisarRoteiroAsync(User.ObterUsuarioId(), id, dto, ct)); }
        catch (Exception ex) { return Erro(ex, "Erro ao revisar o roteiro com IA."); }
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

    // =========================================================================
    // GRAVAÇÕES E CLIPES
    // =========================================================================

    [HttpGet("ideias/{ideiaId:guid}/gravacoes")]
    [ProducesResponseType(typeof(List<StudioGravacaoDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarGravacoes(Guid ideiaId)
    {
        try { return Ok(await _gravacoes.ListarAsync(User.ObterUsuarioId(), ideiaId)); }
        catch (Exception ex) { return Erro(ex, "Erro ao listar as gravações."); }
    }

    /// <summary>Registra a pasta e põe a importação (proxy, capa, transcrição) na fila do agente.</summary>
    [HttpPost("ideias/{ideiaId:guid}/gravacoes")]
    [ProducesResponseType(typeof(StudioGravacaoDTO), StatusCodes.Status201Created)]
    public async Task<IActionResult> CriarGravacao(Guid ideiaId, [FromBody] StudioGravacaoCriarDTO dto)
    {
        try
        {
            var g = await _gravacoes.CriarAsync(User.ObterUsuarioId(), ideiaId, dto);
            return StatusCode(StatusCodes.Status201Created, g);
        }
        catch (Exception ex) { return Erro(ex, "Erro ao importar a gravação."); }
    }

    [HttpPost("gravacoes/{id:guid}/reprocessar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReprocessarGravacao(Guid id, [FromQuery] bool retranscrever = false)
    {
        try
        {
            await _gravacoes.ReprocessarAsync(User.ObterUsuarioId(), id, retranscrever);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao reprocessar a gravação."); }
    }

    [HttpDelete("gravacoes/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ExcluirGravacao(Guid id)
    {
        try
        {
            await _gravacoes.ExcluirAsync(User.ObterUsuarioId(), id);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao excluir a gravação."); }
    }

    /// <summary>Apaga proxies, capas e exportações no PC (os originais nunca são tocados).</summary>
    [HttpPost("ideias/{ideiaId:guid}/limpar")]
    [ProducesResponseType(typeof(StudioTarefaDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> LimparArquivos(Guid ideiaId)
    {
        try { return Ok(await _sequencia.LimparAsync(User.ObterUsuarioId(), ideiaId)); }
        catch (Exception ex) { return Erro(ex, "Erro ao pedir a limpeza dos arquivos."); }
    }

    [HttpGet("ideias/{ideiaId:guid}/clipes")]
    [ProducesResponseType(typeof(List<StudioClipeDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarClipes(Guid ideiaId)
    {
        try { return Ok(await _gravacoes.ListarClipesAsync(User.ObterUsuarioId(), ideiaId)); }
        catch (Exception ex) { return Erro(ex, "Erro ao listar os clipes."); }
    }

    [HttpGet("clipes/{id:guid}")]
    [ProducesResponseType(typeof(StudioClipeDetalheDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterClipe(Guid id)
    {
        try { return Ok(await _gravacoes.ObterClipeAsync(User.ObterUsuarioId(), id)); }
        catch (Exception ex) { return Erro(ex, "Erro ao obter o clipe."); }
    }

    [HttpPut("clipes/{id:guid}")]
    [ProducesResponseType(typeof(StudioClipeDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> AtualizarClipe(Guid id, [FromBody] StudioClipeAtualizarDTO dto)
    {
        try { return Ok(await _gravacoes.AtualizarClipeAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao atualizar o clipe."); }
    }

    // =========================================================================
    // SEQUÊNCIA, EXPORTAÇÃO E SHORTS
    // =========================================================================

    [HttpGet("videos/{id:guid}/sequencia")]
    [ProducesResponseType(typeof(List<StudioSequenciaItemDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterSequencia(Guid id)
    {
        try { return Ok(await _sequencia.ObterAsync(User.ObterUsuarioId(), id)); }
        catch (Exception ex) { return Erro(ex, "Erro ao obter a sequência."); }
    }

    [HttpPut("videos/{id:guid}/sequencia")]
    [ProducesResponseType(typeof(List<StudioSequenciaItemDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SalvarSequencia(Guid id, [FromBody] List<StudioSequenciaItemDTO> itens)
    {
        try { return Ok(await _sequencia.SalvarAsync(User.ObterUsuarioId(), id, itens)); }
        catch (Exception ex) { return Erro(ex, "Erro ao salvar a sequência."); }
    }

    [HttpPost("videos/{id:guid}/exportar")]
    [ProducesResponseType(typeof(StudioTarefaDTO), StatusCodes.Status200OK)]
    public async Task<IActionResult> Exportar(Guid id, [FromBody] StudioExportarDTO dto)
    {
        try { return Ok(await _sequencia.ExportarAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao pedir a exportação."); }
    }

    [HttpPost("videos/{id:guid}/sugerir-shorts")]
    [ProducesResponseType(typeof(List<StudioShortSugestaoDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SugerirShorts(Guid id, CancellationToken ct)
    {
        try { return Ok(await _ia.SugerirShortsAsync(User.ObterUsuarioId(), id, ct)); }
        catch (Exception ex) { return Erro(ex, "Erro ao sugerir shorts."); }
    }

    /// <summary>Cria o short da sugestão, já com o trecho limpo na sequência.</summary>
    [HttpPost("videos/{id:guid}/aceitar-short")]
    [ProducesResponseType(typeof(StudioVideoResponseDTO), StatusCodes.Status201Created)]
    public async Task<IActionResult> AceitarShort(Guid id, [FromBody] StudioShortAceitarDTO dto)
    {
        try
        {
            var video = await _sequencia.AceitarShortAsync(User.ObterUsuarioId(), id, dto, _videos);
            return StatusCode(StatusCodes.Status201Created, video);
        }
        catch (Exception ex) { return Erro(ex, "Erro ao criar o short."); }
    }

    // =========================================================================
    // TAREFAS
    // =========================================================================

    [HttpGet("tarefas")]
    [ProducesResponseType(typeof(List<StudioTarefaDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarTarefas([FromQuery] Guid? referenciaId)
    {
        try { return Ok(await _tarefas.ListarAsync(User.ObterUsuarioId(), referenciaId)); }
        catch (Exception ex) { return Erro(ex, "Erro ao listar as tarefas."); }
    }

    [HttpPost("tarefas/{id:guid}/cancelar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CancelarTarefa(Guid id)
    {
        try
        {
            await _tarefas.CancelarAsync(User.ObterUsuarioId(), id);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao cancelar a tarefa."); }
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
