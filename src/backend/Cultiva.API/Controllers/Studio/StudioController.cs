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
    private readonly ILogger<StudioController> _logger;

    public StudioController(StudioIdeiaService ideias, StudioVideoService videos, ILogger<StudioController> logger)
    {
        _ideias = ideias;
        _videos = videos;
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
