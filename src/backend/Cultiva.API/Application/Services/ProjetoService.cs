using Cultiva.API.Application.DTOs.Auth;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services;

public class ProjetoService
{
    private readonly CultivaDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ProjetoService> _logger;

    public ProjetoService(
        CultivaDbContext context,
        IConfiguration configuration,
        ILogger<ProjetoService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Cria um novo projeto no sistema.
    /// </summary>
    /// <param name="projetoDto">Dados do projeto a ser criado.</param>
    /// <returns>O DTO do projeto criado.</returns>
    /// <exception cref="ArgumentException">Lançada se a empresa ou o proprietário não forem encontrados.</exception>
    public async Task<ProjetoResponseDTO> CreateProjetoAsync(ProjetoRequestDTO projetoDto)
    {
        // Validações básicas
        if (string.IsNullOrWhiteSpace(projetoDto.Titulo))
        {
            throw new ArgumentException("O título do projeto é obrigatório.");
        }

        // Verificar se a Empresa existe
        var empresa = await _context.Empresas.FirstOrDefaultAsync(e => e.Id == projetoDto.EmpresaId && e.Ativo);
        if (empresa == null)
        {
            throw new ArgumentException($"Empresa com ID {projetoDto.EmpresaId} não encontrada.");
        }

        // Verificar se o Proprietário (Usuário) existe
        var proprietario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == projetoDto.UsuarioId && u.Ativo);
        if (proprietario == null)
        {
            throw new ArgumentException($"Proprietário (Usuário) com ID {projetoDto.UsuarioId} não encontrado.");
        }

        var projeto = new Projeto
        {
            Titulo = projetoDto.Titulo,
            Descricao = projetoDto.Descricao,
            NumeroSalic = projetoDto.NumeroSalic,
            Resumo = projetoDto.Resumo,
            Modalidades = projetoDto.Modalidades,
            Objetivo = projetoDto.Objetivo,
            Justificativa = projetoDto.Justificativa,
            Metodologia = projetoDto.Metodologia,
            Segmento = projetoDto.Segmento,
            Status = projetoDto.Status ?? ProjetoStatus.Incluido, // Define um valor padrão se não for fornecido
            Prioridade = projetoDto.Prioridade ?? TarefaPrioridade.Media, // Define um valor padrão
            DtPrevistaInicio = projetoDto.DtPrevistaInicio,
            DtPrevistaFim = projetoDto.DtPrevistaFim,
            PublicoEstimado = projetoDto.PublicoEstimado,
            EmpresaId = projetoDto.EmpresaId,
            UsuarioId = projetoDto.UsuarioId,
            Ativo = true,
            DtCriacao = DateTime.UtcNow
        };

        _context.Projetos.Add(projeto);
        await _context.SaveChangesAsync();

        return MapToProjetoDTO(projeto);
    }

    /// <summary>
    /// Mapeia uma entidade Projeto para um ProjetoResponseDTO.
    /// </summary>
    /// <param name="projeto">A entidade Projeto.</param>
    /// <returns>O DTO correspondente.</returns>
    private ProjetoResponseDTO MapToProjetoDTO(Projeto projeto)
    {
        return new ProjetoResponseDTO
        {
            Id = projeto.Id,
            Titulo = projeto.Titulo,
            Descricao = projeto.Descricao,
            NumeroSalic = projeto.NumeroSalic,
            Resumo = projeto.Resumo,
            Modalidades = projeto.Modalidades,
            Objetivo = projeto.Objetivo,
            Justificativa = projeto.Justificativa,
            Metodologia = projeto.Metodologia,
            Segmento = projeto.Segmento,
            Status = projeto.Status,
            Prioridade = projeto.Prioridade,
            DtPrevistaInicio = projeto.DtPrevistaInicio,
            DtPrevistaFim = projeto.DtPrevistaFim,
            DtAprovacao = projeto.DtAprovacao,
            PublicoEstimado = projeto.PublicoEstimado,
            ResumoIA = projeto.ResumoIA,
            EmpresaId = projeto.EmpresaId,
            EmpresaNome = projeto.Empresa?.RazaoSocial, // Assume que Empresa tem uma propriedade Nome
            UsuarioId = projeto.UsuarioId,
            ProprietarioNome = projeto.Proprietario?.Nome, // Assume que Usuario tem uma propriedade Nome
            DtCriacao = projeto.DtCriacao,
            DtAtualizacao = projeto.DtAtualizacao,
            UsuariosDoProjeto = projeto.UsuariosDoProjeto?.Select(pu => new ProjetoUsuarioDTO
            {
                UsuarioId = pu.UsuarioId,
                UsuarioNome = pu.Usuario?.Nome,
                Role = pu.Role
            }).ToList(),
            HistoricoDoStatus = projeto.HistoricoDoStatus?.Select(hs => new ProjetoHistoricoStatusDTO
            {
                DoStatus = hs.DoStatus,
                ParaStatus = hs.ParaStatus,
                DtAlteracao = hs.DtAlteracao,
                UsuarioId = hs.UsuarioId,
                Observacoes = hs.Observacoes
            }).ToList()
        };
    }
}
