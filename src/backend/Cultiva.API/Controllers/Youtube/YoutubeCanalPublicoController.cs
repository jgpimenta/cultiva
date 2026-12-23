using Cultiva.API.Application.DTOs.Youtube;
using Cultiva.API.Application.Services.Youtube;
using Cultiva.API.Infrastructure.Auth;
using Cultiva.API.Infrastructure.ExternalServices.Youtube;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cultiva.API.Controllers;

/// <summary>Canais do YouTube de terceiros: dados públicos coletados manualmente, com histórico.</summary>
[ApiController]
[Authorize]
[Route("YoutubeCanais")]
public class YoutubeCanalPublicoController : ControllerBase
{
    private const string NaoEncontrado = "Canal não encontrado.";

    private readonly YoutubeCanalPublicoService _service;
    private readonly ILogger<YoutubeCanalPublicoController> _logger;

    public YoutubeCanalPublicoController(YoutubeCanalPublicoService service, ILogger<YoutubeCanalPublicoController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<YoutubeCanalPublicoDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar()
        => Ok(await _service.ListarAsync(User.ObterUsuarioId(), User.EhAdministrador()));

    /// <summary>Cadastra o canal (nome, @handle, link ou ID) e faz a primeira coleta.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(YoutubeCanalPublicoDTO), StatusCodes.Status201Created)]
    public Task<IActionResult> Cadastrar([FromBody] YoutubeCanalPublicoCadastroDTO dto, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            var canal = await _service.CadastrarAsync(dto.Canal, User.ObterUsuarioId(), ct);
            return StatusCode(StatusCodes.Status201Created, canal);
        });

    /// <summary>Coleta os dados públicos atuais e grava no histórico.</summary>
    [HttpPost("{id:guid}/coletar")]
    [ProducesResponseType(typeof(YoutubeCanalPublicoColetaDTO), StatusCodes.Status200OK)]
    public Task<IActionResult> Coletar(Guid id, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            var coleta = await _service.ColetarAsync(id, User.ObterUsuarioId(), User.EhAdministrador(), ct);
            return coleta is null ? NotFound(new { message = NaoEncontrado }) : Ok(coleta);
        });

    [HttpGet("{id:guid}/coletas")]
    [ProducesResponseType(typeof(List<YoutubeCanalPublicoColetaDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Historico(Guid id)
    {
        var lista = await _service.HistoricoAsync(id, User.ObterUsuarioId(), User.EhAdministrador());
        return lista is null ? NotFound(new { message = NaoEncontrado }) : Ok(lista);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remover(Guid id)
        => await _service.RemoverAsync(id, User.ObterUsuarioId(), User.EhAdministrador())
            ? NoContent()
            : NotFound(new { message = NaoEncontrado });

    private async Task<IActionResult> ExecutarAsync(Func<Task<IActionResult>> acao)
    {
        try
        {
            return await acao();
        }
        catch (YoutubeRegraException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (YoutubeApiException ex)
        {
            _logger.LogWarning(ex, "Erro da YouTube Data API ao coletar canal público");
            return StatusCode(StatusCodes.Status502BadGateway, new { message = $"O YouTube recusou a consulta: {ex.Message}" });
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Falha de rede ao consultar o YouTube");
            return StatusCode(StatusCodes.Status502BadGateway, new { message = "Não foi possível falar com o YouTube. Tente de novo." });
        }
    }
}
