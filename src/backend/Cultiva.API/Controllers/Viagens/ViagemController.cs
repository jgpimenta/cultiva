using Cultiva.API.Application.DTOs.Viagens;
using Cultiva.API.Application.Services.Viagens;
using Cultiva.API.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cultiva.API.Controllers;

[ApiController]
[Authorize]
[Route("[controller]")]
public class ViagemController : ControllerBase
{
    private readonly ViagemService _service;
    private readonly ILogger<ViagemController> _logger;

    public ViagemController(ViagemService service, ILogger<ViagemController> logger)
    {
        _service = service;
        _logger = logger;
    }

    // =========================================================================
    // CATÁLOGOS
    // =========================================================================

    [HttpGet("catalogos/moedas")]
    [ProducesResponseType(typeof(List<MoedaDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarMoedas()
    {
        try { return Ok(await _service.ListarMoedasAsync()); }
        catch (Exception ex) { return Erro(ex, "Erro ao listar moedas."); }
    }

    [HttpGet("catalogos/tipos-transporte")]
    [ProducesResponseType(typeof(List<CatalogoDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarTiposTransporte()
    {
        try { return Ok(await _service.ListarTiposTransporteAsync()); }
        catch (Exception ex) { return Erro(ex, "Erro ao listar tipos de transporte."); }
    }

    [HttpGet("catalogos/categorias")]
    [ProducesResponseType(typeof(List<CatalogoDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarCategorias()
    {
        try { return Ok(await _service.ListarCategoriasAsync()); }
        catch (Exception ex) { return Erro(ex, "Erro ao listar categorias."); }
    }

    // =========================================================================
    // COTAÇÕES
    // =========================================================================

    /// <summary>Registra uma cotação manual (ex.: copiada da Wise). Não sobrescreve as anteriores.</summary>
    [HttpPost("nova-cotacao")]
    [ProducesResponseType(typeof(CotacaoResponseDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegistrarCotacao([FromBody] CotacaoRequestDTO dto)
    {
        try
        {
            var cotacao = await _service.RegistrarCotacaoAsync(User.ObterUsuarioId(), dto);
            return StatusCode(StatusCodes.Status201Created, cotacao);
        }
        catch (Exception ex) { return Erro(ex, "Erro ao registrar cotação."); }
    }

    [HttpGet("cotacoes/atuais")]
    [ProducesResponseType(typeof(List<CotacaoResponseDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterCotacoesAtuais()
    {
        try { return Ok(await _service.ObterCotacoesAtuaisAsync()); }
        catch (Exception ex) { return Erro(ex, "Erro ao obter cotações atuais."); }
    }

    [HttpGet("cotacoes/historico/{moedaId:int}")]
    [ProducesResponseType(typeof(List<CotacaoResponseDTO>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarHistoricoCotacoes(int moedaId)
    {
        try { return Ok(await _service.ListarHistoricoAsync(moedaId)); }
        catch (Exception ex) { return Erro(ex, "Erro ao listar histórico de cotações."); }
    }

    // =========================================================================
    // PROJETOS
    // =========================================================================

    [HttpPost("nova-viagem")]
    [ProducesResponseType(typeof(ViagemProjetoResponseDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CriarViagem([FromBody] ViagemProjetoRequestDTO dto)
    {
        try
        {
            var projeto = await _service.CriarProjetoAsync(User.ObterUsuarioId(), dto);
            return CreatedAtAction(nameof(ObterViagemPorId), new { id = projeto.Id }, projeto);
        }
        catch (Exception ex) { return Erro(ex, "Erro ao criar projeto de viagem."); }
    }

    [HttpGet("pesquisar")]
    [ProducesResponseType(typeof(List<ViagemProjetoResponseDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarViagens()
    {
        try { return Ok(await _service.ListarProjetosAsync(User.ObterUsuarioId())); }
        catch (Exception ex) { return Erro(ex, "Erro ao listar projetos de viagem."); }
    }

    [HttpGet("obter-viagem-por-id/{id:guid}")]
    [ProducesResponseType(typeof(ViagemProjetoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterViagemPorId(Guid id)
    {
        try { return Ok(await _service.ObterProjetoAsync(User.ObterUsuarioId(), id)); }
        catch (Exception ex) { return Erro(ex, "Erro ao obter projeto de viagem."); }
    }

    [HttpPut("atualizar-viagem/{id:guid}")]
    [ProducesResponseType(typeof(ViagemProjetoResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AtualizarViagem(Guid id, [FromBody] ViagemProjetoRequestDTO dto)
    {
        try { return Ok(await _service.AtualizarProjetoAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao atualizar projeto de viagem."); }
    }

    [HttpDelete("deletar-viagem/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletarViagem(Guid id)
    {
        try
        {
            await _service.ExcluirProjetoAsync(User.ObterUsuarioId(), id);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao excluir projeto de viagem."); }
    }

    // =========================================================================
    // ROTEIRO (CIDADES)
    // =========================================================================

    [HttpGet("{projetoId:guid}/cidades")]
    [ProducesResponseType(typeof(List<ViagemCidadeResponseDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarCidades(Guid projetoId)
    {
        try { return Ok(await _service.ListarCidadesAsync(User.ObterUsuarioId(), projetoId)); }
        catch (Exception ex) { return Erro(ex, "Erro ao listar cidades do roteiro."); }
    }

    [HttpPost("{projetoId:guid}/cidades")]
    [ProducesResponseType(typeof(ViagemCidadeResponseDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CriarCidade(Guid projetoId, [FromBody] ViagemCidadeRequestDTO dto)
    {
        try
        {
            var cidade = await _service.CriarCidadeAsync(User.ObterUsuarioId(), projetoId, dto);
            return StatusCode(StatusCodes.Status201Created, cidade);
        }
        catch (Exception ex) { return Erro(ex, "Erro ao criar cidade no roteiro."); }
    }

    [HttpPut("cidades/{id:guid}")]
    [ProducesResponseType(typeof(ViagemCidadeResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AtualizarCidade(Guid id, [FromBody] ViagemCidadeRequestDTO dto)
    {
        try { return Ok(await _service.AtualizarCidadeAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao atualizar cidade do roteiro."); }
    }

    [HttpDelete("cidades/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExcluirCidade(Guid id)
    {
        try
        {
            await _service.ExcluirCidadeAsync(User.ObterUsuarioId(), id);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao excluir cidade do roteiro."); }
    }

    // =========================================================================
    // ITENS
    // =========================================================================

    /// <summary>Lista os itens do projeto. Use ?moedas=USD,EUR para colunas extras além do BRL.</summary>
    [HttpGet("{projetoId:guid}/itens")]
    [ProducesResponseType(typeof(List<ViagemItemResponseDTO>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarItens(Guid projetoId, [FromQuery] string? moedas)
    {
        try { return Ok(await _service.ListarItensAsync(User.ObterUsuarioId(), projetoId, SepararCodigos(moedas))); }
        catch (Exception ex) { return Erro(ex, "Erro ao listar itens do projeto."); }
    }

    [HttpPost("{projetoId:guid}/itens")]
    [ProducesResponseType(typeof(ViagemItemResponseDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CriarItem(Guid projetoId, [FromBody] ViagemItemRequestDTO dto)
    {
        try
        {
            var item = await _service.CriarItemAsync(User.ObterUsuarioId(), projetoId, dto);
            return StatusCode(StatusCodes.Status201Created, item);
        }
        catch (Exception ex) { return Erro(ex, "Erro ao criar item."); }
    }

    [HttpGet("itens/{id:guid}")]
    [ProducesResponseType(typeof(ViagemItemResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterItem(Guid id, [FromQuery] string? moedas)
    {
        try { return Ok(await _service.ObterItemAsync(User.ObterUsuarioId(), id, SepararCodigos(moedas))); }
        catch (Exception ex) { return Erro(ex, "Erro ao obter item."); }
    }

    [HttpPut("itens/{id:guid}")]
    [ProducesResponseType(typeof(ViagemItemResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AtualizarItem(Guid id, [FromBody] ViagemItemRequestDTO dto)
    {
        try { return Ok(await _service.AtualizarItemAsync(User.ObterUsuarioId(), id, dto)); }
        catch (Exception ex) { return Erro(ex, "Erro ao atualizar item."); }
    }

    [HttpDelete("itens/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExcluirItem(Guid id)
    {
        try
        {
            await _service.ExcluirItemAsync(User.ObterUsuarioId(), id);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao excluir item."); }
    }

    /// <summary>Marca como comprado e congela a cotação vigente da moeda.</summary>
    [HttpPatch("itens/{id:guid}/comprar")]
    [ProducesResponseType(typeof(ViagemItemResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ComprarItem(Guid id, [FromBody] ComprarItemRequestDTO? dto)
    {
        try { return Ok(await _service.ComprarItemAsync(User.ObterUsuarioId(), id, dto?.DataCompra)); }
        catch (Exception ex) { return Erro(ex, "Erro ao marcar item como comprado."); }
    }

    /// <summary>Desmarca a compra e apaga o congelamento (o item volta a flutuar).</summary>
    [HttpPatch("itens/{id:guid}/desmarcar")]
    [ProducesResponseType(typeof(ViagemItemResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DesmarcarItem(Guid id)
    {
        try { return Ok(await _service.DesmarcarItemAsync(User.ObterUsuarioId(), id)); }
        catch (Exception ex) { return Erro(ex, "Erro ao desmarcar compra do item."); }
    }

    // =========================================================================
    // RESUMO E COMPARATIVO
    // =========================================================================

    /// <summary>Totais por categoria: realizado (comprado), pendente e total, em BRL e nas moedas pedidas.</summary>
    [HttpGet("{projetoId:guid}/resumo")]
    [ProducesResponseType(typeof(ResumoViagemDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterResumo(Guid projetoId, [FromQuery] string? moedas)
    {
        try { return Ok(await _service.ObterResumoAsync(User.ObterUsuarioId(), projetoId, SepararCodigos(moedas))); }
        catch (Exception ex) { return Erro(ex, "Erro ao gerar resumo da viagem."); }
    }

    /// <summary>Define o valor planejado (BRL) de uma categoria na viagem. Valor null ou 0 remove.</summary>
    [HttpPut("{projetoId:guid}/planejado/{categoriaId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DefinirPlanejado(Guid projetoId, int categoriaId, [FromBody] ValorPlanejadoRequestDTO dto)
    {
        try
        {
            await _service.DefinirPlanejadoAsync(User.ObterUsuarioId(), projetoId, categoriaId, dto.Valor);
            return NoContent();
        }
        catch (Exception ex) { return Erro(ex, "Erro ao salvar o valor planejado."); }
    }

    /// <summary>Compara 2 ou mais projetos. Ex.: ?projetos=guid1,guid2&amp;moeda=BRL</summary>
    [HttpGet("comparativo")]
    [ProducesResponseType(typeof(ComparativoDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompararViagens([FromQuery] string projetos, [FromQuery] string? moeda)
    {
        try
        {
            var ids = (SepararCodigos(projetos) ?? Enumerable.Empty<string>())
                .Select(v => Guid.TryParse(v, out var g)
                    ? g
                    : throw new ArgumentException($"ID de projeto inválido: {v}."))
                .ToList();

            return Ok(await _service.CompararProjetosAsync(User.ObterUsuarioId(), ids, moeda));
        }
        catch (Exception ex) { return Erro(ex, "Erro ao comparar projetos."); }
    }

    // =========================================================================
    // AUXILIARES
    // =========================================================================

    private static IEnumerable<string>? SepararCodigos(string? valor) =>
        valor?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>
    /// Mapeia exceções para status HTTP, seguindo o padrão do projeto:
    /// "não encontrad" = 404; demais erros de validação = 400; o resto = 500 com log.
    /// </summary>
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
