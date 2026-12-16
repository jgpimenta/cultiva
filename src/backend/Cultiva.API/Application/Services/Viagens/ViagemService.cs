using Cultiva.API.Application.DTOs.Viagens;
using Cultiva.API.Domain.Entities.Viagens;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Viagens;

/// <summary>
/// Regras do módulo de Gestão de Viagens.
/// Erros de recurso não encontrado usam a mensagem "não encontrad" (padrão do projeto, mapeado para 404).
/// </summary>
public class ViagemService
{
    private readonly CultivaDbContext _context;
    private readonly ILogger<ViagemService> _logger;

    public ViagemService(CultivaDbContext context, ILogger<ViagemService> logger)
    {
        _context = context;
        _logger = logger;
    }

    // =========================================================================
    // CATÁLOGOS
    // =========================================================================

    public async Task<List<MoedaDTO>> ListarMoedasAsync() =>
        await _context.Moedas.AsNoTracking()
            .Where(m => m.Ativo)
            .OrderBy(m => m.Id)
            .Select(m => new MoedaDTO { Id = m.Id, Codigo = m.Codigo, Nome = m.Nome, Simbolo = m.Simbolo })
            .ToListAsync();

    public async Task<List<CatalogoDTO>> ListarTiposTransporteAsync() =>
        await _context.TiposTransporte.AsNoTracking()
            .Where(t => t.Ativo)
            .OrderBy(t => t.Id)
            .Select(t => new CatalogoDTO { Id = t.Id, Nome = t.Nome })
            .ToListAsync();

    public async Task<List<CatalogoDTO>> ListarCategoriasAsync() =>
        await _context.ViagemCategorias.AsNoTracking()
            .Where(c => c.Ativo)
            .OrderBy(c => c.Ordem)
            .Select(c => new CatalogoDTO { Id = c.Id, Nome = c.Nome })
            .ToListAsync();

    // =========================================================================
    // COTAÇÕES (manuais, histórico)
    // =========================================================================

    public async Task<CotacaoResponseDTO> RegistrarCotacaoAsync(Guid usuarioId, CotacaoRequestDTO dto)
    {
        if (dto.Taxa <= 0)
            throw new ArgumentException("A taxa deve ser maior que zero.");

        if (dto.MoedaId == Moeda.BrlId)
            throw new ArgumentException("O real (BRL) é a moeda de referência e não recebe cotação.");

        var moeda = await _context.Moedas.FirstOrDefaultAsync(m => m.Id == dto.MoedaId && m.Ativo)
            ?? throw new ArgumentException($"Moeda inválida (ID {dto.MoedaId}).");

        var cotacao = new CotacaoMoeda
        {
            MoedaId = moeda.Id,
            Taxa = dto.Taxa,
            DataHoraRegistro = dto.DataHoraRegistro ?? DateTimeOffset.UtcNow,
            UsuarioId = usuarioId,
            DtCriacao = DateTime.UtcNow
        };

        _context.CotacoesMoeda.Add(cotacao);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Cotação de {Codigo} registrada: {Taxa}", moeda.Codigo, cotacao.Taxa);

        return new CotacaoResponseDTO
        {
            Id = cotacao.Id,
            MoedaId = moeda.Id,
            Codigo = moeda.Codigo,
            Taxa = cotacao.Taxa,
            DataHoraRegistro = cotacao.DataHoraRegistro
        };
    }

    public async Task<List<CotacaoResponseDTO>> ObterCotacoesAtuaisAsync()
    {
        var atuais = await CarregarCotacoesAtuaisAsync();
        var moedas = await CarregarMoedasAsync();

        return atuais.Values
            .OrderBy(c => c.MoedaId)
            .Select(c => new CotacaoResponseDTO
            {
                Id = c.Id,
                MoedaId = c.MoedaId,
                Codigo = moedas[c.MoedaId].Codigo,
                Taxa = c.Taxa,
                DataHoraRegistro = c.DataHoraRegistro
            })
            .ToList();
    }

    public async Task<List<CotacaoResponseDTO>> ListarHistoricoAsync(int moedaId)
    {
        var moeda = await _context.Moedas.AsNoTracking().FirstOrDefaultAsync(m => m.Id == moedaId)
            ?? throw new ArgumentException($"Moeda com ID {moedaId} não encontrada.");

        return await _context.CotacoesMoeda.AsNoTracking()
            .Where(c => c.MoedaId == moedaId)
            .OrderByDescending(c => c.DataHoraRegistro)
            .Take(200)
            .Select(c => new CotacaoResponseDTO
            {
                Id = c.Id,
                MoedaId = c.MoedaId,
                Codigo = moeda.Codigo,
                Taxa = c.Taxa,
                DataHoraRegistro = c.DataHoraRegistro
            })
            .ToListAsync();
    }

    /// <summary>Última cotação de cada moeda (chave = MoedaId).</summary>
    private async Task<Dictionary<int, CotacaoMoeda>> CarregarCotacoesAtuaisAsync()
    {
        var maxPorMoeda = _context.CotacoesMoeda
            .GroupBy(c => c.MoedaId)
            .Select(g => new { MoedaId = g.Key, Data = g.Max(x => x.DataHoraRegistro) });

        var cotacoes = await (
            from c in _context.CotacoesMoeda.AsNoTracking()
            join m in maxPorMoeda on new { c.MoedaId, c.DataHoraRegistro } equals new { m.MoedaId, DataHoraRegistro = m.Data }
            select c
        ).ToListAsync();

        // Mais de uma cotação com o mesmo instante: fica a primeira
        return cotacoes
            .GroupBy(c => c.MoedaId)
            .ToDictionary(g => g.Key, g => g.First());
    }

    /// <summary>
    /// Cotações usadas nos cálculos de uma viagem: as atuais, trocadas pelas taxas fixas
    /// da viagem quando ela tiver (viagens que já aconteceram).
    /// </summary>
    private static Dictionary<int, CotacaoMoeda> AplicarCotacoesFixas(
        IReadOnlyDictionary<int, CotacaoMoeda> atuais, IEnumerable<ViagemCotacaoFixa> fixas)
    {
        var resultado = new Dictionary<int, CotacaoMoeda>(atuais);
        foreach (var fixa in fixas)
            resultado[fixa.MoedaId] = CotacaoMoeda.Fixa(fixa.MoedaId, fixa.Taxa);
        return resultado;
    }

    private async Task<Dictionary<int, CotacaoMoeda>> CarregarCotacoesDaViagemAsync(Guid projetoId)
    {
        var atuais = await CarregarCotacoesAtuaisAsync();
        var fixas = await _context.ViagensCotacaoFixa.AsNoTracking()
            .Where(f => f.ViagemProjetoId == projetoId)
            .ToListAsync();
        return AplicarCotacoesFixas(atuais, fixas);
    }

    private async Task<Dictionary<int, Moeda>> CarregarMoedasAsync() =>
        await _context.Moedas.AsNoTracking()
            .Where(m => m.Ativo)
            .ToDictionaryAsync(m => m.Id);

    // =========================================================================
    // PROJETOS
    // =========================================================================

    public async Task<ViagemProjetoResponseDTO> CriarProjetoAsync(Guid usuarioId, ViagemProjetoRequestDTO dto)
    {
        ValidarPeriodo(dto.DataInicio, dto.DataFim, "A data final do projeto não pode ser anterior à inicial.");
        var fixas = await ValidarCotacoesFixasAsync(dto.CotacoesFixas);

        var projeto = new ViagemProjeto
        {
            Nome = dto.Nome.Trim(),
            DataInicio = dto.DataInicio,
            DataFim = dto.DataFim,
            UsuarioId = usuarioId,
            Ativo = true,
            DtCriacao = DateTime.UtcNow
        };
        foreach (var (moedaId, taxa) in fixas)
            projeto.CotacoesFixas.Add(new ViagemCotacaoFixa { MoedaId = moedaId, Taxa = taxa });

        _context.ViagensProjeto.Add(projeto);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Projeto de viagem criado: {ProjetoId}", projeto.Id);
        return await ObterProjetoAsync(usuarioId, projeto.Id);
    }

    public async Task<List<ViagemProjetoResponseDTO>> ListarProjetosAsync(Guid usuarioId) =>
        await _context.ViagensProjeto.AsNoTracking()
            .Where(p => p.UsuarioId == usuarioId)
            .OrderByDescending(p => p.DtCriacao)
            .Select(p => new ViagemProjetoResponseDTO
            {
                Id = p.Id,
                Nome = p.Nome,
                DataInicio = p.DataInicio,
                DataFim = p.DataFim,
                TotalItens = p.Itens.Count(),
                DtCriacao = p.DtCriacao,
                CotacoesFixas = p.CotacoesFixas
                    .OrderBy(f => f.MoedaId)
                    .Select(f => new ViagemCotacaoFixaDTO { MoedaId = f.MoedaId, Codigo = f.Moeda.Codigo, Taxa = f.Taxa })
                    .ToList()
            })
            .ToListAsync();

    public async Task<ViagemProjetoResponseDTO> ObterProjetoAsync(Guid usuarioId, Guid projetoId)
    {
        var projeto = await ObterProjetoDoUsuarioAsync(usuarioId, projetoId);
        var total = await _context.ViagemItens.CountAsync(i => i.ViagemProjetoId == projetoId);
        var fixas = await _context.ViagensCotacaoFixa.AsNoTracking()
            .Where(f => f.ViagemProjetoId == projetoId)
            .OrderBy(f => f.MoedaId)
            .Select(f => new ViagemCotacaoFixaDTO { MoedaId = f.MoedaId, Codigo = f.Moeda.Codigo, Taxa = f.Taxa })
            .ToListAsync();

        var dto = MapearProjeto(projeto, total);
        dto.CotacoesFixas = fixas;
        return dto;
    }

    public async Task<ViagemProjetoResponseDTO> AtualizarProjetoAsync(Guid usuarioId, Guid projetoId, ViagemProjetoRequestDTO dto)
    {
        ValidarPeriodo(dto.DataInicio, dto.DataFim, "A data final do projeto não pode ser anterior à inicial.");

        var fixas = await ValidarCotacoesFixasAsync(dto.CotacoesFixas);

        var projeto = await ObterProjetoDoUsuarioAsync(usuarioId, projetoId);
        projeto.Nome = dto.Nome.Trim();
        projeto.DataInicio = dto.DataInicio;
        projeto.DataFim = dto.DataFim;
        projeto.DtAtualizacao = DateTime.UtcNow;

        // A lista enviada substitui as taxas fixas anteriores (itens já comprados mantêm o valor congelado)
        var anteriores = await _context.ViagensCotacaoFixa
            .Where(f => f.ViagemProjetoId == projetoId)
            .ToListAsync();
        foreach (var anterior in anteriores)
        {
            if (fixas.TryGetValue(anterior.MoedaId, out var taxa))
                anterior.Taxa = taxa;
            else
                _context.ViagensCotacaoFixa.Remove(anterior);
        }
        foreach (var (moedaId, taxa) in fixas.Where(f => anteriores.All(a => a.MoedaId != f.Key)))
            _context.ViagensCotacaoFixa.Add(new ViagemCotacaoFixa { ViagemProjetoId = projetoId, MoedaId = moedaId, Taxa = taxa });

        await _context.SaveChangesAsync();
        return await ObterProjetoAsync(usuarioId, projetoId);
    }

    public async Task ExcluirProjetoAsync(Guid usuarioId, Guid projetoId)
    {
        var projeto = await ObterProjetoDoUsuarioAsync(usuarioId, projetoId);
        projeto.Ativo = false;
        projeto.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    /// <summary>Confere as taxas fixas enviadas e devolve MoedaId → Taxa.</summary>
    private async Task<Dictionary<int, decimal>> ValidarCotacoesFixasAsync(List<ViagemCotacaoFixaDTO>? cotacoes)
    {
        var resultado = new Dictionary<int, decimal>();
        if (cotacoes is null || cotacoes.Count == 0)
            return resultado;

        var moedas = await CarregarMoedasAsync();
        foreach (var c in cotacoes)
        {
            if (c.MoedaId == Moeda.BrlId)
                throw new ArgumentException("O real (BRL) não precisa de cotação fixa.");
            if (!moedas.TryGetValue(c.MoedaId, out var moeda))
                throw new ArgumentException($"Moeda {c.MoedaId} não encontrada.");
            if (c.Taxa <= 0)
                throw new ArgumentException($"Informe uma taxa maior que zero para {moeda.Codigo}.");
            if (!resultado.TryAdd(c.MoedaId, c.Taxa))
                throw new ArgumentException($"A moeda {moeda.Codigo} foi informada mais de uma vez.");
        }
        return resultado;
    }

    private async Task<ViagemProjeto> ObterProjetoDoUsuarioAsync(Guid usuarioId, Guid projetoId) =>
        await _context.ViagensProjeto.FirstOrDefaultAsync(p => p.Id == projetoId && p.UsuarioId == usuarioId)
        ?? throw new ArgumentException($"Projeto com ID {projetoId} não encontrado.");

    private static ViagemProjetoResponseDTO MapearProjeto(ViagemProjeto p, int totalItens) => new()
    {
        Id = p.Id,
        Nome = p.Nome,
        DataInicio = p.DataInicio,
        DataFim = p.DataFim,
        TotalItens = totalItens,
        DtCriacao = p.DtCriacao
    };

    // =========================================================================
    // ROTEIRO (CIDADES)
    // =========================================================================

    public async Task<List<ViagemCidadeResponseDTO>> ListarCidadesAsync(Guid usuarioId, Guid projetoId)
    {
        await ObterProjetoDoUsuarioAsync(usuarioId, projetoId);

        var cidades = await _context.ViagensCidade.AsNoTracking()
            .Include(c => c.Atividades)
            .Where(c => c.ViagemProjetoId == projetoId)
            .OrderBy(c => c.Ordem)
            .ThenBy(c => c.DataInicio)
            .ToListAsync();
        return cidades.Select(MapearCidade).ToList();
    }

    public async Task<ViagemCidadeResponseDTO> CriarCidadeAsync(Guid usuarioId, Guid projetoId, ViagemCidadeRequestDTO dto)
    {
        await ObterProjetoDoUsuarioAsync(usuarioId, projetoId);
        ValidarPeriodo(dto.DataInicio, dto.DataFim, "A data final da cidade não pode ser anterior à inicial.");

        var cidade = new ViagemCidade
        {
            ViagemProjetoId = projetoId,
            Pais = dto.Pais.Trim(),
            Cidade = dto.Cidade.Trim(),
            DataInicio = dto.DataInicio,
            DataFim = dto.DataFim,
            Ordem = dto.Ordem,
            Observacoes = string.IsNullOrWhiteSpace(dto.Observacoes) ? null : dto.Observacoes.Trim(),
            Endereco = string.IsNullOrWhiteSpace(dto.Endereco) ? null : dto.Endereco.Trim(),
            Ativo = true,
            DtCriacao = DateTime.UtcNow
        };

        _context.ViagensCidade.Add(cidade);
        await _context.SaveChangesAsync();
        return MapearCidade(cidade);
    }

    public async Task<ViagemCidadeResponseDTO> AtualizarCidadeAsync(Guid usuarioId, Guid cidadeId, ViagemCidadeRequestDTO dto)
    {
        ValidarPeriodo(dto.DataInicio, dto.DataFim, "A data final da cidade não pode ser anterior à inicial.");

        var cidade = await ObterCidadeDoUsuarioAsync(usuarioId, cidadeId);
        cidade.Pais = dto.Pais.Trim();
        cidade.Cidade = dto.Cidade.Trim();
        cidade.DataInicio = dto.DataInicio;
        cidade.DataFim = dto.DataFim;
        cidade.Ordem = dto.Ordem;
        cidade.Observacoes = string.IsNullOrWhiteSpace(dto.Observacoes) ? null : dto.Observacoes.Trim();
        cidade.Endereco = string.IsNullOrWhiteSpace(dto.Endereco) ? null : dto.Endereco.Trim();
        cidade.DtAtualizacao = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return MapearCidade(cidade);
    }

    public async Task ExcluirCidadeAsync(Guid usuarioId, Guid cidadeId)
    {
        var cidade = await ObterCidadeDoUsuarioAsync(usuarioId, cidadeId);

        // Itens ligados à cidade ficam sem cidade (o custo continua existindo)
        var itens = await _context.ViagemItens
            .Where(i => i.ViagemCidadeId == cidadeId)
            .ToListAsync();
        foreach (var item in itens)
            item.ViagemCidadeId = null;

        cidade.Ativo = false;
        cidade.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    private async Task<ViagemCidade> ObterCidadeDoUsuarioAsync(Guid usuarioId, Guid cidadeId) =>
        await _context.ViagensCidade
            .Include(c => c.Projeto)
            .FirstOrDefaultAsync(c => c.Id == cidadeId && c.Projeto.UsuarioId == usuarioId)
        ?? throw new ArgumentException($"Cidade com ID {cidadeId} não encontrada.");

    private static ViagemCidadeResponseDTO MapearCidade(ViagemCidade c) => new()
    {
        Id = c.Id,
        Pais = c.Pais,
        Cidade = c.Cidade,
        DataInicio = c.DataInicio,
        DataFim = c.DataFim,
        Ordem = c.Ordem,
        Observacoes = c.Observacoes,
        Endereco = c.Endereco,
        Atividades = c.Atividades
            .Where(a => a.Ativo)
            .OrderBy(a => a.Ordem)
            .Select(MapearAtividade)
            .ToList()
    };

    // =========================================================================
    // O QUE FAZER NA CIDADE
    // =========================================================================

    public async Task<ViagemCidadeAtividadeResponseDTO> CriarAtividadeAsync(
        Guid usuarioId, Guid cidadeId, ViagemCidadeAtividadeRequestDTO dto)
    {
        var cidade = await ObterCidadeDoUsuarioAsync(usuarioId, cidadeId);
        ValidarDiaNaCidade(cidade, dto.Data);

        var ultima = await _context.ViagensCidadeAtividade
            .Where(a => a.ViagemCidadeId == cidadeId)
            .MaxAsync(a => (int?)a.Ordem) ?? 0;

        var atividade = new ViagemCidadeAtividade
        {
            ViagemCidadeId = cidadeId,
            Ordem = ultima + 1,
            Ativo = true,
            DtCriacao = DateTime.UtcNow
        };
        PreencherAtividade(atividade, dto);

        _context.ViagensCidadeAtividade.Add(atividade);
        await _context.SaveChangesAsync();
        return MapearAtividade(atividade);
    }

    public async Task<ViagemCidadeAtividadeResponseDTO> AtualizarAtividadeAsync(
        Guid usuarioId, Guid atividadeId, ViagemCidadeAtividadeRequestDTO dto)
    {
        var atividade = await ObterAtividadeDoUsuarioAsync(usuarioId, atividadeId);
        ValidarDiaNaCidade(atividade.Cidade, dto.Data);

        PreencherAtividade(atividade, dto);
        atividade.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return MapearAtividade(atividade);
    }

    public async Task ExcluirAtividadeAsync(Guid usuarioId, Guid atividadeId)
    {
        var atividade = await ObterAtividadeDoUsuarioAsync(usuarioId, atividadeId);
        atividade.Ativo = false;
        atividade.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    /// <summary>Recebe os IDs das atividades da cidade na nova ordem.</summary>
    public async Task<List<ViagemCidadeAtividadeResponseDTO>> OrdenarAtividadesAsync(
        Guid usuarioId, Guid cidadeId, List<Guid> ids)
    {
        await ObterCidadeDoUsuarioAsync(usuarioId, cidadeId);

        var atividades = await _context.ViagensCidadeAtividade
            .Where(a => a.ViagemCidadeId == cidadeId)
            .ToListAsync();
        if (ids.Count != atividades.Count || ids.Distinct().Count() != ids.Count ||
            atividades.Any(a => !ids.Contains(a.Id)))
            throw new ArgumentException("A lista enviada não corresponde às atividades da cidade. Recarregue a página.");

        for (var i = 0; i < ids.Count; i++)
        {
            var atividade = atividades.First(a => a.Id == ids[i]);
            if (atividade.Ordem == i + 1) continue;
            atividade.Ordem = i + 1;
            atividade.DtAtualizacao = DateTime.UtcNow;
        }
        await _context.SaveChangesAsync();
        return atividades.OrderBy(a => a.Ordem).Select(MapearAtividade).ToList();
    }

    private async Task<ViagemCidadeAtividade> ObterAtividadeDoUsuarioAsync(Guid usuarioId, Guid atividadeId) =>
        await _context.ViagensCidadeAtividade
            .Include(a => a.Cidade).ThenInclude(c => c.Projeto)
            .FirstOrDefaultAsync(a => a.Id == atividadeId && a.Cidade.Projeto.UsuarioId == usuarioId)
        ?? throw new ArgumentException($"Atividade com ID {atividadeId} não encontrada.");

    private static void ValidarDiaNaCidade(ViagemCidade cidade, DateOnly? dia)
    {
        if (dia is { } d && (d < cidade.DataInicio || d > cidade.DataFim))
            throw new ArgumentException(
                $"O dia precisa estar entre {cidade.DataInicio:dd/MM/yyyy} e {cidade.DataFim:dd/MM/yyyy} ({cidade.Cidade}).");
    }

    private static void PreencherAtividade(ViagemCidadeAtividade a, ViagemCidadeAtividadeRequestDTO dto)
    {
        a.Nome = dto.Nome.Trim();
        a.Data = dto.Data;
        a.Horario = dto.Horario is { } h ? new TimeOnly(h.Hour, h.Minute) : null;
        a.Endereco = string.IsNullOrWhiteSpace(dto.Endereco) ? null : dto.Endereco.Trim();
    }

    private static ViagemCidadeAtividadeResponseDTO MapearAtividade(ViagemCidadeAtividade a) => new()
    {
        Id = a.Id,
        ViagemCidadeId = a.ViagemCidadeId,
        Nome = a.Nome,
        Data = a.Data,
        Horario = a.Horario,
        Endereco = a.Endereco,
        Ordem = a.Ordem
    };

    // =========================================================================
    // DESLOCAMENTOS DO ROTEIRO (mesma sequência das cidades)
    // =========================================================================

    public async Task<List<ViagemDeslocamentoResponseDTO>> ListarDeslocamentosAsync(Guid usuarioId, Guid projetoId)
    {
        await ObterProjetoDoUsuarioAsync(usuarioId, projetoId);

        var lista = await _context.ViagensDeslocamento.AsNoTracking()
            .Include(d => d.Tipo)
            .Where(d => d.ViagemProjetoId == projetoId)
            .OrderBy(d => d.Ordem)
            .ThenBy(d => d.DataHoraSaida)
            .ToListAsync();
        return lista.Select(MapearDeslocamento).ToList();
    }

    public async Task<ViagemDeslocamentoResponseDTO> CriarDeslocamentoAsync(
        Guid usuarioId, Guid projetoId, ViagemDeslocamentoRequestDTO dto)
    {
        await ObterProjetoDoUsuarioAsync(usuarioId, projetoId);
        var tipo = await ObterTipoTransporteAsync(dto.TipoTransporteId);

        var deslocamento = new ViagemDeslocamento
        {
            ViagemProjetoId = projetoId,
            Ordem = await ProximaOrdemDoRoteiroAsync(projetoId),
            Ativo = true,
            DtCriacao = DateTime.UtcNow
        };
        PreencherDeslocamento(deslocamento, dto);
        deslocamento.Tipo = tipo;

        _context.ViagensDeslocamento.Add(deslocamento);
        await _context.SaveChangesAsync();
        return MapearDeslocamento(deslocamento);
    }

    public async Task<ViagemDeslocamentoResponseDTO> AtualizarDeslocamentoAsync(
        Guid usuarioId, Guid deslocamentoId, ViagemDeslocamentoRequestDTO dto)
    {
        var deslocamento = await ObterDeslocamentoDoUsuarioAsync(usuarioId, deslocamentoId);
        var tipo = await ObterTipoTransporteAsync(dto.TipoTransporteId);

        PreencherDeslocamento(deslocamento, dto);
        deslocamento.Tipo = tipo;
        deslocamento.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return MapearDeslocamento(deslocamento);
    }

    public async Task ExcluirDeslocamentoAsync(Guid usuarioId, Guid deslocamentoId)
    {
        var deslocamento = await ObterDeslocamentoDoUsuarioAsync(usuarioId, deslocamentoId);
        deslocamento.Ativo = false;
        deslocamento.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    /// <summary>Nova ordem do roteiro inteiro (cidades e deslocamentos juntos).</summary>
    public async Task OrdenarRoteiroAsync(Guid usuarioId, Guid projetoId, List<RoteiroPosicaoDTO> posicoes)
    {
        await ObterProjetoDoUsuarioAsync(usuarioId, projetoId);

        var cidades = await _context.ViagensCidade.Where(c => c.ViagemProjetoId == projetoId).ToListAsync();
        var deslocamentos = await _context.ViagensDeslocamento.Where(d => d.ViagemProjetoId == projetoId).ToListAsync();

        var chaves = posicoes.Select(p => (Tipo: p.Tipo.Trim().ToLowerInvariant(), p.Id)).ToList();
        var esperadas = cidades.Select(c => (Tipo: "cidade", c.Id))
            .Concat(deslocamentos.Select(d => (Tipo: "deslocamento", d.Id)))
            .ToHashSet();
        if (chaves.Count != esperadas.Count || chaves.Distinct().Count() != chaves.Count ||
            chaves.Any(k => !esperadas.Contains(k)))
            throw new ArgumentException("A lista enviada não corresponde ao roteiro. Recarregue a página.");

        var agora = DateTime.UtcNow;
        for (var i = 0; i < chaves.Count; i++)
        {
            var ordem = i + 1;
            if (chaves[i].Tipo == "cidade")
            {
                var c = cidades.First(x => x.Id == chaves[i].Id);
                if (c.Ordem != ordem) { c.Ordem = ordem; c.DtAtualizacao = agora; }
            }
            else
            {
                var d = deslocamentos.First(x => x.Id == chaves[i].Id);
                if (d.Ordem != ordem) { d.Ordem = ordem; d.DtAtualizacao = agora; }
            }
        }
        await _context.SaveChangesAsync();
    }

    private async Task<int> ProximaOrdemDoRoteiroAsync(Guid projetoId)
    {
        var cidades = await _context.ViagensCidade
            .Where(c => c.ViagemProjetoId == projetoId).MaxAsync(c => (int?)c.Ordem) ?? 0;
        var deslocamentos = await _context.ViagensDeslocamento
            .Where(d => d.ViagemProjetoId == projetoId).MaxAsync(d => (int?)d.Ordem) ?? 0;
        return Math.Max(cidades, deslocamentos) + 1;
    }

    private async Task<TipoTransporte> ObterTipoTransporteAsync(int id) =>
        await _context.TiposTransporte.FirstOrDefaultAsync(t => t.Id == id && t.Ativo)
        ?? throw new ArgumentException($"Tipo de deslocamento inválido (ID {id}).");

    private async Task<ViagemDeslocamento> ObterDeslocamentoDoUsuarioAsync(Guid usuarioId, Guid deslocamentoId) =>
        await _context.ViagensDeslocamento
            .Include(d => d.Projeto)
            .FirstOrDefaultAsync(d => d.Id == deslocamentoId && d.Projeto.UsuarioId == usuarioId)
        ?? throw new ArgumentException($"Deslocamento com ID {deslocamentoId} não encontrado.");

    private static void PreencherDeslocamento(ViagemDeslocamento d, ViagemDeslocamentoRequestDTO dto)
    {
        d.TipoTransporteId = dto.TipoTransporteId;
        d.LocalSaida = dto.LocalSaida.Trim();
        d.LocalChegada = dto.LocalChegada.Trim();
        d.DataHoraSaida = SemSegundos(dto.DataHoraSaida);
        d.DataHoraChegada = SemSegundos(dto.DataHoraChegada);
        d.Observacoes = string.IsNullOrWhiteSpace(dto.Observacoes) ? null : dto.Observacoes.Trim();
    }

    /// <summary>Horário de parede: descarta segundos e o "Kind" (nunca converte fuso).</summary>
    private static DateTime? SemSegundos(DateTime? valor) =>
        valor is { } v
            ? new DateTime(v.Year, v.Month, v.Day, v.Hour, v.Minute, 0, DateTimeKind.Unspecified)
            : null;

    private static ViagemDeslocamentoResponseDTO MapearDeslocamento(ViagemDeslocamento d) => new()
    {
        Id = d.Id,
        TipoTransporteId = d.TipoTransporteId,
        TipoTransporteNome = d.Tipo?.Nome ?? string.Empty,
        LocalSaida = d.LocalSaida,
        LocalChegada = d.LocalChegada,
        DataHoraSaida = d.DataHoraSaida,
        DataHoraChegada = d.DataHoraChegada,
        DuracaoMinutos = d.DataHoraSaida is { } s && d.DataHoraChegada is { } c
            ? (int)Math.Round((c - s).TotalMinutes)
            : null,
        Ordem = d.Ordem,
        Observacoes = d.Observacoes
    };

    // =========================================================================
    // ITENS
    // =========================================================================

    public async Task<List<ViagemItemResponseDTO>> ListarItensAsync(Guid usuarioId, Guid projetoId, IEnumerable<string>? moedas)
    {
        await ObterProjetoDoUsuarioAsync(usuarioId, projetoId);

        var solicitadas = ResolverMoedas(moedas, await CarregarMoedasAsync(), padraoBrl: false);
        var cotacoes = await CarregarCotacoesDaViagemAsync(projetoId);

        var itens = await ConsultaItens().AsNoTracking()
            .Where(i => i.ViagemProjetoId == projetoId)
            .OrderBy(i => i.Categoria.Ordem)
            .ThenBy(i => i.Descricao)
            .ToListAsync();

        return itens.Select(i => MapearItem(i, solicitadas, cotacoes)).ToList();
    }

    public async Task<ViagemItemResponseDTO> ObterItemAsync(Guid usuarioId, Guid itemId, IEnumerable<string>? moedas = null)
    {
        var item = await ConsultaItens().AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == itemId)
            ?? throw new ArgumentException($"Item com ID {itemId} não encontrado.");

        await ObterProjetoDoUsuarioAsync(usuarioId, item.ViagemProjetoId);

        var solicitadas = ResolverMoedas(moedas, await CarregarMoedasAsync(), padraoBrl: false);
        var cotacoes = await CarregarCotacoesDaViagemAsync(item.ViagemProjetoId);
        return MapearItem(item, solicitadas, cotacoes);
    }

    public async Task<ViagemItemResponseDTO> CriarItemAsync(Guid usuarioId, Guid projetoId, ViagemItemRequestDTO dto)
    {
        await ObterProjetoDoUsuarioAsync(usuarioId, projetoId);
        await ValidarItemAsync(projetoId, dto);

        var item = new ViagemItem
        {
            ViagemProjetoId = projetoId,
            Ativo = true,
            DtCriacao = DateTime.UtcNow
        };

        AplicarDadosItem(item, dto);
        SincronizarExtensoes(item, dto);

        _context.ViagemItens.Add(item);
        await _context.SaveChangesAsync();

        return await ObterItemAsync(usuarioId, item.Id);
    }

    public async Task<ViagemItemResponseDTO> AtualizarItemAsync(Guid usuarioId, Guid itemId, ViagemItemRequestDTO dto)
    {
        var item = await CarregarItemDoUsuarioAsync(usuarioId, itemId);

        // Congelamento depende do valor e da moeda: para mudar, é preciso desmarcar a compra antes
        if (item.Comprado && (dto.ValorOriginal != item.ValorOriginal || dto.MoedaId != item.MoedaId))
            throw new InvalidOperationException("Desmarque a compra antes de alterar o valor ou a moeda do item.");

        await ValidarItemAsync(item.ViagemProjetoId, dto);

        AplicarDadosItem(item, dto);
        SincronizarExtensoes(item, dto);
        item.DtAtualizacao = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return await ObterItemAsync(usuarioId, itemId);
    }

    public async Task ExcluirItemAsync(Guid usuarioId, Guid itemId)
    {
        var item = await CarregarItemDoUsuarioAsync(usuarioId, itemId);
        item.Ativo = false;
        item.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Marca como comprado e congela a cotação vigente da moeda.
    /// Item em BRL não usa cotação.
    /// </summary>
    public async Task<ViagemItemResponseDTO> ComprarItemAsync(Guid usuarioId, Guid itemId, DateTimeOffset? dataCompra)
    {
        var item = await CarregarItemDoUsuarioAsync(usuarioId, itemId);

        if (item.Comprado)
            throw new InvalidOperationException("O item já está marcado como comprado.");

        CotacaoMoeda? cotacao = null;
        if (item.MoedaId != Moeda.BrlId)
        {
            // Viagem com taxa fixa congela pela taxa fixa; senão, pela cotação atual
            var cotacoes = await CarregarCotacoesDaViagemAsync(item.ViagemProjetoId);
            cotacoes.TryGetValue(item.MoedaId, out cotacao);
        }

        item.Comprar(dataCompra ?? DateTimeOffset.UtcNow, cotacao);

        // Hospedagem comprada vira o endereço da cidade no roteiro (se ainda não houver um)
        if (item.ViagemCidadeId is { } cidadeId && !string.IsNullOrWhiteSpace(item.Hospedagem?.Endereco))
        {
            var cidade = await _context.ViagensCidade.FirstOrDefaultAsync(c => c.Id == cidadeId);
            if (cidade is not null && string.IsNullOrWhiteSpace(cidade.Endereco))
            {
                cidade.Endereco = item.Hospedagem.Endereco.Trim();
                cidade.DtAtualizacao = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync();
        _logger.LogInformation("Item {ItemId} comprado", itemId);

        return await ObterItemAsync(usuarioId, itemId);
    }

    /// <summary>Coloca o item de volta nos totais ou tira dele (opção descartada).</summary>
    public async Task<ViagemItemResponseDTO> ConsiderarItemAsync(Guid usuarioId, Guid itemId, bool considerar)
    {
        var item = await CarregarItemDoUsuarioAsync(usuarioId, itemId);

        if (!considerar && item.Comprado)
            throw new InvalidOperationException("Item comprado sempre conta no total. Desmarque a compra antes.");

        item.Desconsiderado = !considerar;
        item.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return await ObterItemAsync(usuarioId, itemId);
    }

    /// <summary>Apaga o congelamento: o item volta a flutuar com a cotação atual.</summary>
    public async Task<ViagemItemResponseDTO> DesmarcarItemAsync(Guid usuarioId, Guid itemId)
    {
        var item = await CarregarItemDoUsuarioAsync(usuarioId, itemId);
        item.Desmarcar();

        await _context.SaveChangesAsync();
        return await ObterItemAsync(usuarioId, itemId);
    }

    private IQueryable<ViagemItem> ConsultaItens() =>
        _context.ViagemItens
            .Include(i => i.Categoria)
            .Include(i => i.Moeda)
            .Include(i => i.Cidade)
            .Include(i => i.Transporte).ThenInclude(t => t!.Tipo)
            .Include(i => i.Hospedagem);

    /// <summary>Carrega o item para alteração (rastreado), checando o dono pelo projeto.</summary>
    private async Task<ViagemItem> CarregarItemDoUsuarioAsync(Guid usuarioId, Guid itemId)
    {
        var item = await _context.ViagemItens
            .Include(i => i.Transporte)
            .Include(i => i.Hospedagem)
            .Include(i => i.Projeto)
            .FirstOrDefaultAsync(i => i.Id == itemId)
            ?? throw new ArgumentException($"Item com ID {itemId} não encontrado.");

        if (item.Projeto is null || item.Projeto.UsuarioId != usuarioId)
            throw new ArgumentException($"Item com ID {itemId} não encontrado.");

        return item;
    }

    private async Task ValidarItemAsync(Guid projetoId, ViagemItemRequestDTO dto)
    {
        if (dto.Transporte is not null && dto.Hospedagem is not null)
            throw new ArgumentException("Um item pode ter detalhes de transporte ou de hospedagem, não os dois.");

        if (dto.ValorOriginal < 0)
            throw new ArgumentException("O valor não pode ser negativo.");

        // Referências no corpo da requisição retornam 400 (não 404)
        if (!await _context.ViagemCategorias.AnyAsync(c => c.Id == dto.ViagemCategoriaId && c.Ativo))
            throw new ArgumentException($"Categoria inválida (ID {dto.ViagemCategoriaId}).");

        if (!await _context.Moedas.AnyAsync(m => m.Id == dto.MoedaId && m.Ativo))
            throw new ArgumentException($"Moeda inválida (ID {dto.MoedaId}).");

        if (dto.ViagemCidadeId is { } cidadeId &&
            !await _context.ViagensCidade.AnyAsync(c => c.Id == cidadeId && c.ViagemProjetoId == projetoId && c.Ativo))
            throw new ArgumentException($"Cidade inválida para este projeto (ID {cidadeId}).");

        if (dto.Transporte is { } t)
        {
            if (!await _context.TiposTransporte.AnyAsync(x => x.Id == t.TipoTransporteId && x.Ativo))
                throw new ArgumentException($"Tipo de transporte inválido (ID {t.TipoTransporteId}).");

            if (t.DataHoraSaida is { } saida && t.DataHoraChegada is { } chegada && chegada < saida)
                throw new ArgumentException("A chegada não pode ser anterior à saída.");

            if (t.TempoViagemMinutos is < 0)
                throw new ArgumentException("O tempo de viagem não pode ser negativo.");
        }

        if (dto.Hospedagem is { } h && h.CheckOut <= h.CheckIn)
            throw new ArgumentException("O check-out deve ser posterior ao check-in.");
    }

    private static void AplicarDadosItem(ViagemItem item, ViagemItemRequestDTO dto)
    {
        item.ViagemCidadeId = dto.ViagemCidadeId;
        item.ViagemCategoriaId = dto.ViagemCategoriaId;
        item.Descricao = dto.Descricao.Trim();
        item.ValorOriginal = dto.ValorOriginal;
        item.MoedaId = dto.MoedaId;
        item.Observacoes = dto.Observacoes?.Trim();
        item.Link = dto.Link?.Trim();
        item.Desconsiderado = !item.Comprado && dto.Desconsiderado;
    }

    /// <summary>Mantém no máximo uma extensão (transporte ou hospedagem), conforme o DTO.</summary>
    private void SincronizarExtensoes(ViagemItem item, ViagemItemRequestDTO dto)
    {
        if (dto.Transporte is null && item.Transporte is not null)
        {
            _context.Remove(item.Transporte);
            item.Transporte = null;
        }

        if (dto.Hospedagem is null && item.Hospedagem is not null)
        {
            _context.Remove(item.Hospedagem);
            item.Hospedagem = null;
        }

        if (dto.Transporte is { } t)
        {
            item.Transporte ??= new ViagemItemTransporte { ViagemItemId = item.Id };
            item.Transporte.TipoTransporteId = t.TipoTransporteId;
            item.Transporte.Origem = t.Origem?.Trim() ?? string.Empty;
            item.Transporte.Destino = t.Destino?.Trim() ?? string.Empty;
            item.Transporte.DataHoraSaida = t.DataHoraSaida;
            item.Transporte.DataHoraChegada = t.DataHoraChegada;
            item.Transporte.TempoViagemMinutos = t.TempoViagemMinutos;
        }

        if (dto.Hospedagem is { } h)
        {
            item.Hospedagem ??= new ViagemItemHospedagem { ViagemItemId = item.Id };
            item.Hospedagem.NomeLocal = h.NomeLocal.Trim();
            item.Hospedagem.Endereco = h.Endereco?.Trim();
            item.Hospedagem.LinkReserva = h.LinkReserva?.Trim();
            item.Hospedagem.CheckIn = h.CheckIn;
            item.Hospedagem.CheckOut = h.CheckOut;
        }
    }

    // =========================================================================
    // RESUMO
    // =========================================================================

    public async Task<ResumoViagemDTO> ObterResumoAsync(Guid usuarioId, Guid projetoId, IEnumerable<string>? moedas)
    {
        var projeto = await ObterProjetoDoUsuarioAsync(usuarioId, projetoId);

        var solicitadas = ResolverMoedas(moedas, await CarregarMoedasAsync(), padraoBrl: true);
        var cotacoes = await CarregarCotacoesDaViagemAsync(projetoId);

        var itens = await ConsultaItens().AsNoTracking()
            .Where(i => i.ViagemProjetoId == projetoId)
            .ToListAsync();

        var categorias = await _context.ViagemCategorias.AsNoTracking()
            .OrderBy(c => c.Ordem)
            .ToListAsync();

        var planejados = await _context.ViagensCategoriaPlanejado.AsNoTracking()
            .Where(p => p.ViagemProjetoId == projetoId)
            .ToDictionaryAsync(p => p.ViagemCategoriaId, p => p.ValorPlanejado);

        // Todas as categorias aparecem, mesmo sem itens (valores zerados), para planejar o orçamento
        var porCategoria = categorias
            .Select(c => new ResumoCategoriaDTO
            {
                Id = c.Id,
                Nome = c.Nome,
                Valores = CalcularValores(itens.Where(i => i.ViagemCategoriaId == c.Id).ToList(), solicitadas, cotacoes),
                Planejado = planejados.TryGetValue(c.Id, out var valor) ? valor : null
            })
            .ToList();

        return new ResumoViagemDTO
        {
            ProjetoId = projeto.Id,
            Nome = projeto.Nome,
            Moedas = solicitadas.Select(m => m.Codigo).ToList(),
            Categorias = porCategoria,
            Totais = CalcularValores(itens, solicitadas, cotacoes),
            PlanejadoTotal = planejados.Count > 0 ? planejados.Values.Sum() : null
        };
    }

    /// <summary>Define (ou remove, com null/zero) o valor planejado em BRL de uma categoria na viagem.</summary>
    public async Task DefinirPlanejadoAsync(Guid usuarioId, Guid projetoId, int categoriaId, decimal? valor)
    {
        await ObterProjetoDoUsuarioAsync(usuarioId, projetoId);

        if (!await _context.ViagemCategorias.AnyAsync(c => c.Id == categoriaId))
            throw new ArgumentException($"Categoria {categoriaId} não encontrada.");
        if (valor < 0)
            throw new ArgumentException("O valor planejado não pode ser negativo.");

        var atual = await _context.ViagensCategoriaPlanejado
            .FirstOrDefaultAsync(p => p.ViagemProjetoId == projetoId && p.ViagemCategoriaId == categoriaId);

        if (valor is null or 0)
        {
            if (atual is not null)
                _context.ViagensCategoriaPlanejado.Remove(atual);
        }
        else if (atual is null)
        {
            _context.ViagensCategoriaPlanejado.Add(new ViagemCategoriaPlanejado
            {
                ViagemProjetoId = projetoId,
                ViagemCategoriaId = categoriaId,
                ValorPlanejado = Math.Round(valor.Value, 2, MidpointRounding.AwayFromZero)
            });
        }
        else
        {
            atual.ValorPlanejado = Math.Round(valor.Value, 2, MidpointRounding.AwayFromZero);
        }

        await _context.SaveChangesAsync();
    }

    // =========================================================================
    // COMPARATIVO
    // =========================================================================

    public async Task<ComparativoDTO> CompararProjetosAsync(Guid usuarioId, IReadOnlyList<Guid> projetoIds, string? moeda)
    {
        var ids = projetoIds.Distinct().ToList();
        if (ids.Count < 2)
            throw new ArgumentException("Informe ao menos dois projetos para comparar.");

        var projetos = await _context.ViagensProjeto.AsNoTracking()
            .Where(p => ids.Contains(p.Id) && p.UsuarioId == usuarioId)
            .ToListAsync();

        if (projetos.Count != ids.Count)
            throw new ArgumentException("Um ou mais projetos informados não foram encontrados.");

        var alvo = ResolverMoedas(moeda is null ? null : new[] { moeda }, await CarregarMoedasAsync(), padraoBrl: true);
        var codigo = alvo[0].Codigo;
        var atuais = await CarregarCotacoesAtuaisAsync();
        var todasFixas = await _context.ViagensCotacaoFixa.AsNoTracking()
            .Where(f => ids.Contains(f.ViagemProjetoId))
            .ToListAsync();
        // Cada viagem com as suas cotações (fixas, quando tiver)
        var cotacoesPorProjeto = ids.ToDictionary(
            id => id,
            id => AplicarCotacoesFixas(atuais, todasFixas.Where(f => f.ViagemProjetoId == id)));

        var itens = await ConsultaItens().AsNoTracking()
            .Where(i => ids.Contains(i.ViagemProjetoId))
            .ToListAsync();

        var categorias = await _context.ViagemCategorias.AsNoTracking()
            .OrderBy(c => c.Ordem)
            .ToListAsync();

        var linhasProjeto = ids.Select(id =>
        {
            var projeto = projetos.First(p => p.Id == id);
            var valores = CalcularValores(itens.Where(i => i.ViagemProjetoId == id).ToList(), alvo, cotacoesPorProjeto[id]);

            return new ComparativoProjetoDTO
            {
                ProjetoId = id,
                Nome = projeto.Nome,
                Realizado = valores.Realizado.Convertidos[codigo],
                Pendente = valores.Pendente.Convertidos[codigo],
                Total = valores.Total.Convertidos[codigo],
                ItensSemCotacao = valores.ItensSemCotacao
            };
        }).ToList();

        var linhasCategoria = categorias
            .Select(c => new { Categoria = c, Itens = itens.Where(i => i.ViagemCategoriaId == c.Id).ToList() })
            .Where(x => x.Itens.Count > 0)
            .Select(x => new ComparativoCategoriaDTO
            {
                Id = x.Categoria.Id,
                Nome = x.Categoria.Nome,
                Totais = ids.ToDictionary(
                    id => id,
                    id => CalcularValores(x.Itens.Where(i => i.ViagemProjetoId == id).ToList(), alvo, cotacoesPorProjeto[id])
                        .Total.Convertidos[codigo])
            })
            .ToList();

        return new ComparativoDTO
        {
            Moeda = codigo,
            Projetos = linhasProjeto,
            Categorias = linhasCategoria
        };
    }

    // =========================================================================
    // CÁLCULOS E MAPEAMENTOS
    // =========================================================================

    /// <summary>
    /// Valor do item em BRL: congelado se comprado; se não, pela cotação atual.
    /// Retorna null quando não há cotação para a moeda.
    /// </summary>
    private static decimal? CalcularValorBrl(ViagemItem item, IReadOnlyDictionary<int, CotacaoMoeda> cotacoes)
    {
        if (item.Comprado)
            return item.ValorBrlCongelado;

        if (item.MoedaId == Moeda.BrlId)
            return item.ValorOriginal;

        if (cotacoes.TryGetValue(item.MoedaId, out var cotacao))
            return Math.Round(item.ValorOriginal * cotacao.Taxa, 2, MidpointRounding.AwayFromZero);

        return null;
    }

    /// <summary>Converte um valor em BRL para a moeda de destino pela cotação atual.</summary>
    private static decimal? ConverterDeBrl(decimal brl, int moedaDestinoId, IReadOnlyDictionary<int, CotacaoMoeda> cotacoes)
    {
        if (moedaDestinoId == Moeda.BrlId)
            return brl;

        if (cotacoes.TryGetValue(moedaDestinoId, out var cotacao))
            return Math.Round(brl / cotacao.Taxa, 2, MidpointRounding.AwayFromZero);

        return null;
    }

    private static ValorMultiMoedaDTO ValorEm(decimal brl, IReadOnlyList<Moeda> moedas, IReadOnlyDictionary<int, CotacaoMoeda> cotacoes)
    {
        var dto = new ValorMultiMoedaDTO { Brl = brl };
        foreach (var moeda in moedas)
            dto.Convertidos[moeda.Codigo] = ConverterDeBrl(brl, moeda.Id, cotacoes);
        return dto;
    }

    private static ValoresDTO CalcularValores(
        IEnumerable<ViagemItem> itens,
        IReadOnlyList<Moeda> moedas,
        IReadOnlyDictionary<int, CotacaoMoeda> cotacoes)
    {
        decimal realizado = 0;
        decimal pendente = 0;
        int semCotacao = 0;

        // Item desconsiderado (opção descartada) fica fora de todos os totais
        foreach (var item in itens.Where(i => !i.Desconsiderado))
        {
            var brl = CalcularValorBrl(item, cotacoes);
            if (brl is null)
            {
                semCotacao++;
                continue;
            }

            if (item.Comprado)
                realizado += brl.Value;
            else
                pendente += brl.Value;
        }

        return new ValoresDTO
        {
            Realizado = ValorEm(realizado, moedas, cotacoes),
            Pendente = ValorEm(pendente, moedas, cotacoes),
            Total = ValorEm(realizado + pendente, moedas, cotacoes),
            ItensSemCotacao = semCotacao
        };
    }

    private static ViagemItemResponseDTO MapearItem(
        ViagemItem item,
        IReadOnlyList<Moeda> moedas,
        IReadOnlyDictionary<int, CotacaoMoeda> cotacoes)
    {
        var brl = CalcularValorBrl(item, cotacoes);

        var dto = new ViagemItemResponseDTO
        {
            Id = item.Id,
            ViagemCidadeId = item.ViagemCidadeId,
            CidadeNome = item.Cidade?.Cidade,
            CategoriaId = item.ViagemCategoriaId,
            CategoriaNome = item.Categoria.Nome,
            Descricao = item.Descricao,
            ValorOriginal = item.ValorOriginal,
            MoedaId = item.MoedaId,
            MoedaCodigo = item.Moeda.Codigo,
            Comprado = item.Comprado,
            Desconsiderado = item.Desconsiderado,
            DataCompra = item.DataCompra,
            ValorBrlCongelado = item.ValorBrlCongelado,
            ValorBrlAtual = brl,
            Observacoes = item.Observacoes,
            Link = item.Link,
            ComoChegar = item.ComoChegar,
            ComoChegarGeradoEm = item.ComoChegarGeradoEm
        };

        foreach (var moeda in moedas)
            dto.Valores[moeda.Codigo] = brl is null ? null : ConverterDeBrl(brl.Value, moeda.Id, cotacoes);

        if (item.Transporte is not null)
        {
            dto.Transporte = new ViagemItemTransporteResponseDTO
            {
                TipoTransporteId = item.Transporte.TipoTransporteId,
                TipoTransporteNome = item.Transporte.Tipo?.Nome ?? string.Empty,
                Origem = item.Transporte.Origem,
                Destino = item.Transporte.Destino,
                DataHoraSaida = item.Transporte.DataHoraSaida,
                DataHoraChegada = item.Transporte.DataHoraChegada,
                TempoViagemMinutos = item.Transporte.TempoViagemMinutos
            };
        }

        if (item.Hospedagem is not null)
        {
            dto.Hospedagem = new ViagemItemHospedagemResponseDTO
            {
                NomeLocal = item.Hospedagem.NomeLocal,
                Endereco = item.Hospedagem.Endereco,
                LinkReserva = item.Hospedagem.LinkReserva,
                CheckIn = item.Hospedagem.CheckIn,
                CheckOut = item.Hospedagem.CheckOut,
                Noites = (item.Hospedagem.CheckOut.Date - item.Hospedagem.CheckIn.Date).Days
            };
        }

        return dto;
    }

    /// <summary>
    /// Resolve códigos ISO (ex.: "USD") para moedas ativas.
    /// Sem códigos: retorna BRL se padraoBrl, senão lista vazia.
    /// </summary>
    private static List<Moeda> ResolverMoedas(
        IEnumerable<string>? codigos,
        IReadOnlyDictionary<int, Moeda> moedasPorId,
        bool padraoBrl)
    {
        var lista = codigos?
            .Select(c => c.Trim().ToUpperInvariant())
            .Where(c => c.Length > 0)
            .Distinct()
            .ToList() ?? new List<string>();

        if (lista.Count == 0)
            return padraoBrl ? new List<Moeda> { moedasPorId[Moeda.BrlId] } : new List<Moeda>();

        var resultado = new List<Moeda>();
        foreach (var codigo in lista)
        {
            var moeda = moedasPorId.Values.FirstOrDefault(m => m.Codigo == codigo)
                ?? throw new ArgumentException($"Moeda '{codigo}' não é suportada.");
            resultado.Add(moeda);
        }

        return resultado;
    }

    private static void ValidarPeriodo(DateOnly? inicio, DateOnly? fim, string mensagem)
    {
        if (inicio.HasValue && fim.HasValue && fim.Value < inicio.Value)
            throw new ArgumentException(mensagem);
    }
}
