using Cultiva.API.Application.DTOs.RedesSociais;
using Cultiva.API.Application.Services;
using Cultiva.API.Application.Services.RedesSociais;
using Cultiva.API.Domain.Entities.RedesSociais;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Cultiva.API.Controllers;

[ApiController]
[Authorize]
[Route("[controller]")]
public class PostagemRedeSocialController : ControllerBase
{
    private readonly PostagemRedeSocialService _postagemService;
    private readonly AcessoProjetoService _acesso;
    private readonly ILogger<PostagemRedeSocialController> _logger;

    public PostagemRedeSocialController(
        PostagemRedeSocialService postagemService,
        AcessoProjetoService acesso,
        ILogger<PostagemRedeSocialController> logger)
    {
        _postagemService = postagemService;
        _acesso = acesso;
        _logger = logger;
    }

    private const string MensagemSemPermissao = "Você não tem permissão para esta ação nas postagens deste projeto.";

    /// <summary>
    /// Função do usuário logado no projeto da postagem. Postagem sem projeto:
    /// só o administrador tem acesso.
    /// </summary>
    private async Task<FuncaoNoProjeto?> FuncaoNoProjetoAsync(Guid? projetoId)
    {
        if (User.EhAdministrador())
        {
            return FuncaoNoProjeto.Proprietario;
        }

        if (!projetoId.HasValue)
        {
            return null;
        }

        return await _acesso.ObterFuncaoAsync(projetoId.Value, User.ObterUsuarioId(), false);
    }

    private IActionResult SemAcesso(FuncaoNoProjeto? funcao, string naoEncontrado)
        => funcao is null
            ? NotFound(new { message = naoEncontrado })
            : StatusCode(StatusCodes.Status403Forbidden, new { message = MensagemSemPermissao });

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

            if (dto.ProjetoId == Guid.Empty && !User.EhAdministrador())
            {
                return BadRequest(new { message = "Selecione um projeto para a postagem." });
            }

            var funcao = await FuncaoNoProjetoAsync(dto.ProjetoId);
            if (!AcessoProjetoService.PodeEditarPostagens(funcao))
            {
                return SemAcesso(funcao, "Projeto não encontrado.");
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
            // Precisa poder editar postagens no projeto atual e no projeto de destino
            var existente = await _postagemService.ObterPostagemPorIdAsync(id);
            var funcaoAtual = existente is null ? null : await FuncaoNoProjetoAsync(existente.ProjetoId);
            if (existente is null || !AcessoProjetoService.PodeEditarPostagens(funcaoAtual))
            {
                return SemAcesso(funcaoAtual, $"Postagem com ID {id} não encontrada.");
            }

            if (dto.ProjetoId != existente.ProjetoId)
            {
                var funcaoDestino = await FuncaoNoProjetoAsync(dto.ProjetoId);
                if (!AcessoProjetoService.PodeEditarPostagens(funcaoDestino))
                {
                    return SemAcesso(funcaoDestino, "Projeto de destino não encontrado.");
                }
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
        if (postagem != null && !AcessoProjetoService.PodeVer(await FuncaoNoProjetoAsync(postagem.ProjetoId)))
        {
            postagem = null;
        }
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
        IQueryable<Guid>? visiveis = User.EhAdministrador()
            ? null
            : _acesso.ProjetosVisiveis(User.ObterUsuarioId(), false).Select(p => p.Id);

        var postagens = await _postagemService.PesquisarPostagensAsync(projetoId, redeSocial, status, formatoDaPostagem, dtInicio, dtFim, visiveis);

        var resposta = postagens.Select(MapToDTO).ToList();
        return Ok(resposta);
    }

    [HttpPatch("status/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AlterarStatusPostagem(Guid id, [FromBody] StatusPostagem novoStatus)
    {
        var existente = await _postagemService.ObterPostagemPorIdAsync(id);
        var funcao = existente is null ? null : await FuncaoNoProjetoAsync(existente.ProjetoId);
        if (existente is null || !AcessoProjetoService.PodeEditarPostagens(funcao))
        {
            return SemAcesso(funcao, $"Postagem com ID {id} não encontrada.");
        }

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
        var existente = await _postagemService.ObterPostagemPorIdAsync(id);
        var funcao = existente is null ? null : await FuncaoNoProjetoAsync(existente.ProjetoId);
        if (existente is null || !AcessoProjetoService.PodeExcluirPostagens(funcao))
        {
            return SemAcesso(funcao, $"Postagem com ID {id} não encontrada.");
        }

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
