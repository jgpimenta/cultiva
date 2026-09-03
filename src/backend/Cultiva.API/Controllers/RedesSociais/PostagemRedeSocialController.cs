using Cultiva.API.Application.DTOs.RedesSociais;
using Cultiva.API.Application.Services.RedesSociais;
using Cultiva.API.Domain.Entities.RedesSociais;
using Cultiva.API.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Cultiva.API.Controllers;

[ApiController]
[Route("[controller]")]
public class PostagemRedeSocialController : ControllerBase
{
    private readonly PostagemRedeSocialService _postagemService;
    private readonly ILogger<PostagemRedeSocialController> _logger;

    public PostagemRedeSocialController(
        PostagemRedeSocialService postagemService,
        ILogger<PostagemRedeSocialController> logger)
    {
        _postagemService = postagemService;
        _logger = logger;
    }

    [Authorize]
    [HttpPost("nova-postagem")]
    [ProducesResponseType(typeof(PostagemRedeSocialResponseDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CriarPostagem([FromBody] PostagemRedeSocialRequestDTO dto)
    {
        try
        {
            var usuarioAtualId = ObterUserId();
            if (usuarioAtualId == Guid.Empty)
            {
                return Unauthorized(new { message = "Usuário não autenticado." });
            }

            var novaPostagem = new PostagemRedeSocial
            {
                ProjetoId = dto.ProjetoId,
                RedeSocial = dto.RedeSocial,
                DtPublicacao = dto.DtPublicacao,
                FormatoDaPostagem = dto.FormatoDaPostagem,
                Titulo = dto.Titulo,
                TemaPauta = dto.TemaPauta,
                CTA = dto.CTA,
                Link = dto.Link,
                Legenda = dto.Legenda,
                ObjetivoDaPostagem = dto.ObjetivoDaPostagem,
                Status = dto.Status ?? StatusPostagem.Planejado,
                UsuarioResponsavelId = usuarioAtualId,
                Ativo = true,
                DtCriacao = DateTime.UtcNow
            };

            var postagemCriada = await _postagemService.CriarPostagemAsync(novaPostagem);
            return CreatedAtAction(nameof(ObterPostagemPorId), new { id = postagemCriada.Id }, MapToDTO(postagemCriada));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro de validação ao criar postagem: {Message}", ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao criar postagem.");
            var resultMessage = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = resultMessage });
        }
    }

    [Authorize]
    [HttpPut("atualizar-postagem/{id}")]
    [ProducesResponseType(typeof(PostagemRedeSocialResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AtualizarPostagem(Guid id, [FromBody] PostagemRedeSocialRequestDTO dto)
    {
        try
        {
            var usuarioAtualId = ObterUserId();
            if (usuarioAtualId == Guid.Empty)
            {
                return Unauthorized(new { message = "Usuário não autenticado." });
            }
            var postagem = new PostagemRedeSocial
            {
                RedeSocial = dto.RedeSocial,
                DtPublicacao = dto.DtPublicacao,
                FormatoDaPostagem = dto.FormatoDaPostagem,
                Titulo = dto.Titulo,
                TemaPauta = dto.TemaPauta,
                CTA = dto.CTA,
                Link = dto.Link,
                Legenda = dto.Legenda,
                ObjetivoDaPostagem = dto.ObjetivoDaPostagem,
                Status = dto.Status ?? StatusPostagem.Planejado,
                UsuarioResponsavelId = usuarioAtualId,
                ProjetoId = dto.ProjetoId
            };

            var postagemAtualizada = await _postagemService.AtualizarPostagemAsync(id, postagem);
            return Ok(MapToDTO(postagemAtualizada));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erro ao atualizar postagem {Id}: {Message}", id, ex.Message);
            if (ex.Message.Contains("não encontrada"))
            {
                return NotFound(new { message = ex.Message });
            }
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao atualizar postagem com ID {Id}.", id);
            var resultMessage = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = resultMessage });
        }
    }

    [HttpGet("obter-postagem-por-id/{id}")]
    [ProducesResponseType(typeof(PostagemRedeSocialResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPostagemPorId(Guid id)
    {
        var postagem = await _postagemService.ObterPostagemPorIdAsync(id);
        if (postagem == null)
        {
            return NotFound(new { message = $"Postagem com ID {id} não encontrada." });
        }
        return Ok(MapToDTO(postagem));
    }

    [HttpGet("pesquisar")]
    [ProducesResponseType(typeof(IEnumerable<PostagemRedeSocialResponseDTO>), StatusCodes.Status200OK)]
    public async Task<IActionResult> PesquisarPostagens(
        [FromQuery] Guid? projetoId,
        [FromQuery] RedeSocial? redeSocial,
        [FromQuery] StatusPostagem? status,
        [FromQuery] FormatoPostagem? formatoDaPostagem,
        [FromQuery] DateTime? dtInicio,
        [FromQuery] DateTime? dtFim)
    {
        var postagens = await _postagemService.PesquisarPostagensAsync(
            projetoId, redeSocial, status, formatoDaPostagem, dtInicio, dtFim);

        var resposta = postagens.Select(MapToDTO).ToList();
        return Ok(resposta);
    }

    [HttpPatch("status/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AlterarStatusPostagem(Guid id, [FromBody] StatusPostagem novoStatus)
    {
        try
        {
            await _postagemService.AlterarStatusPostagemAsync(id, novoStatus);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpDelete("deletar-postagem/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletarPostagem(Guid id)
    {
        try
        {
            await _postagemService.DeletarPostagemAsync(id);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    private static PostagemRedeSocialResponseDTO MapToDTO(PostagemRedeSocial p)
    {
        return new PostagemRedeSocialResponseDTO
        {
            Id = p.Id,
            ProjetoId = p.ProjetoId,
            ProjetoTitulo = p.Projeto?.Titulo,
            RedeSocial = p.RedeSocial,
            DtPublicacao = p.DtPublicacao,
            FormatoDaPostagem = p.FormatoDaPostagem,  
            Titulo = p.Titulo,
            TemaPauta = p.TemaPauta,
            CTA = p.CTA,
            Link = p.Link,
            Legenda = p.Legenda,
            ObjetivoDaPostagem = p.ObjetivoDaPostagem,
            Status = p.Status,
            DtCriacao = p.DtCriacao,
            DtAtualizacao = p.DtAtualizacao
        };
    }
        private Guid ObterUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                       ?? User.FindFirst("sub")?.Value;

        if (Guid.TryParse(userIdClaim, out var userId))
            return userId;

        return Guid.Empty;
    }
}
