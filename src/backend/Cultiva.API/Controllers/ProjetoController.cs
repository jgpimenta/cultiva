using Cultiva.API.Application.DTOs.Auth;
using Cultiva.API.Application.Services;
using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cultiva.API.Controllers;

[ApiController]
[Route("[controller]")]
public class ProjetoController : ControllerBase
{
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
