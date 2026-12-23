using System.Text.Json;
using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Domain.Entities.Studio;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>Vídeos em produção e suas etapas.</summary>
public class StudioProducaoService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly CultivaDbContext _context;
    private readonly StudioModeloService _modelos;
    private readonly StudioTarefaService _tarefas;

    public StudioProducaoService(CultivaDbContext context, StudioModeloService modelos, StudioTarefaService tarefas)
    {
        _context = context;
        _modelos = modelos;
        _tarefas = tarefas;
    }

    // ── Vídeos ──────────────────────────────────────────────────────────────

    public async Task<List<StudioProducaoResumoDTO>> ListarAsync(Guid usuarioId)
    {
        var lista = await _context.StudioProducoes.AsNoTracking()
            .Where(p => p.UsuarioId == usuarioId)
            .Select(p => new
            {
                Producao = p,
                Etapas = p.Etapas.Select(e => new StudioEtapa { Tipo = e.Tipo, Nome = e.Nome, Fase = e.Fase, Ordem = e.Ordem, Status = e.Status }).ToList()
            })
            .ToListAsync();

        return lista
            .Select(x => Resumir(new StudioProducaoResumoDTO(), x.Producao, x.Etapas))
            .OrderBy(p => p.DataPublicacao ?? DateOnly.MaxValue)
            .ThenByDescending(p => p.Prioridade)
            .ThenByDescending(p => p.DtCriacao)
            .ToList();
    }

    public async Task<StudioProducaoDTO> ObterAsync(Guid usuarioId, Guid id)
    {
        var p = await _context.StudioProducoes.AsNoTracking().AsSplitQuery()
            .Include(x => x.Etapas).Include(x => x.Transcricao)
            .FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId)
            ?? throw NaoEncontrado(id);

        // Dica, ferramenta e prompts continuam valendo mesmo se a etapa saiu do modelo
        var idsModelo = p.Etapas.Where(e => e.ModeloId != null).Select(e => e.ModeloId!.Value).ToList();
        var modelos = await _context.StudioEtapaModelos.IgnoreQueryFilters().AsNoTracking()
            .Where(m => idsModelo.Contains(m.Id)).ToDictionaryAsync(m => m.Id);
        var prompts = await _context.StudioPrompts.AsNoTracking()
            .Where(x => x.UsuarioId == usuarioId && idsModelo.Contains(x.ModeloId)).OrderBy(x => x.Ordem).ToListAsync();

        var dto = Resumir(new StudioProducaoDTO(), p, p.Etapas);
        dto.Metadados = MapearMetadados(p);
        var config = await _context.StudioConfiguracoes.Where(c => c.UsuarioId == usuarioId)
            .Select(c => new { c.RodapeDescricao, c.PromptMetadados }).FirstOrDefaultAsync();
        dto.RodapeDescricao = config?.RodapeDescricao;
        dto.PromptMetadados = config?.PromptMetadados;
        dto.Etapas = p.Etapas.OrderBy(e => e.Ordem).Select(e =>
        {
            var etapa = Mapear(e);
            if (e.ModeloId is { } mid && modelos.TryGetValue(mid, out var m))
            {
                etapa.Dica = m.Dica;
                etapa.FerramentaNome = m.FerramentaNome;
                etapa.FerramentaUrl = m.FerramentaUrl;
                // Sem modelo ativo não dá para criar prompts novos
                if (!m.Ativo) etapa.ModeloId = null;
                etapa.Prompts = prompts.Where(x => x.ModeloId == mid).Select(StudioModeloService.Mapear).ToList();
            }
            return etapa;
        }).ToList();
        if (p.Transcricao is { } t)
            dto.Transcricao = StudioTranscricaoService.Mapear(t, await _tarefas.UltimaAsync(usuarioId, t.Id));
        return dto;
    }

    /// <summary>Cria o vídeo com uma cópia das etapas ligadas no modelo do usuário.</summary>
    public async Task<StudioProducaoDTO> CriarAsync(Guid usuarioId, StudioProducaoCriarDTO dto)
    {
        var modelos = (await _modelos.ObterOuCriarAsync(usuarioId)).Where(m => m.Ligada).ToList();
        var ideia = StudioConfiguracaoService.Limpar(dto.Ideia);
        var p = new StudioProducao
        {
            UsuarioId = usuarioId,
            Titulo = dto.Titulo.Trim(),
            Local = StudioConfiguracaoService.Limpar(dto.Local),
            Prioridade = dto.Prioridade,
            DataGravacao = dto.DataGravacao,
            DataPublicacao = dto.DataPublicacao,
            Etapas = modelos.Select((m, k) => new StudioEtapa
            {
                ModeloId = m.Id,
                Tipo = m.Tipo,
                Fase = m.Fase,
                Ordem = k + 1,
                Nome = m.Nome,
                Instrucoes = m.Instrucoes,
                Conteudo = m.Tipo == StudioEtapaTipo.Ideia ? ideia : null,
                Status = m.Tipo == StudioEtapaTipo.Ideia && ideia is not null ? StudioEtapaStatus.EmAndamento : StudioEtapaStatus.Pendente,
                ChecklistJson = GravarChecklist((m.Checklist ?? "").Split('\n').Select(t => new StudioChecklistItemDTO { Texto = t }))
            }).ToList()
        };
        _context.StudioProducoes.Add(p);
        await _context.SaveChangesAsync();
        return await ObterAsync(usuarioId, p.Id);
    }

    public async Task<StudioProducaoResumoDTO> AtualizarAsync(Guid usuarioId, Guid id, StudioProducaoAtualizarDTO dto)
    {
        var p = await _context.StudioProducoes.Include(x => x.Etapas).FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId)
            ?? throw NaoEncontrado(id);
        var url = StudioConfiguracaoService.Limpar(dto.UrlYoutube);
        if (url is not null && !StudioModeloService.UrlWeb(url))
            throw new ArgumentException("O link do vídeo precisa começar com http:// ou https://.");

        p.Titulo = dto.Titulo.Trim();
        p.Local = StudioConfiguracaoService.Limpar(dto.Local);
        p.Prioridade = dto.Prioridade;
        p.DataGravacao = dto.DataGravacao;
        p.DataPublicacao = dto.DataPublicacao;
        p.UrlYoutube = url;
        p.Arquivada = dto.Arquivada;
        p.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return Resumir(new StudioProducaoResumoDTO(), p, p.Etapas);
    }

    public async Task<StudioMetadadosDTO> SalvarMetadadosAsync(Guid usuarioId, Guid id, StudioMetadadosDTO dto)
    {
        var p = await _context.StudioProducoes.Include(x => x.Etapas.Where(e => e.Tipo == StudioEtapaTipo.Metadados))
            .FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId)
            ?? throw NaoEncontrado(id);
        p.YtTitulo = StudioConfiguracaoService.Limpar(dto.Titulo);
        p.YtDescricao = StudioConfiguracaoService.Limpar(dto.Descricao);
        p.YtCapitulos = StudioConfiguracaoService.Limpar(dto.Capitulos);
        p.YtTags = StudioConfiguracaoService.Limpar(dto.Tags);
        p.YtHashtags = StudioConfiguracaoService.Limpar(dto.Hashtags);
        p.YtComentarioFixado = StudioConfiguracaoService.Limpar(dto.ComentarioFixado);
        p.DtAtualizacao = DateTime.UtcNow;
        foreach (var e in p.Etapas.Where(e => e.Status == StudioEtapaStatus.Pendente))
            e.Status = StudioEtapaStatus.EmAndamento;
        await _context.SaveChangesAsync();
        return MapearMetadados(p);
    }

    public async Task ExcluirAsync(Guid usuarioId, Guid id)
    {
        var p = await _context.StudioProducoes.FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId)
            ?? throw NaoEncontrado(id);
        p.Ativo = false;
        p.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    // ── Etapas ──────────────────────────────────────────────────────────────

    public async Task<StudioEtapaDTO> AtualizarEtapaAsync(Guid usuarioId, Guid id, StudioEtapaAtualizarDTO dto)
    {
        if (!Enum.IsDefined(dto.Status)) throw new ArgumentException("Situação inválida.");
        var e = await ObterEtapaAsync(usuarioId, id);

        var conteudo = StudioConfiguracaoService.Limpar(dto.Conteudo);
        var checklist = GravarChecklist(dto.Checklist);
        var mexeu = conteudo != e.Conteudo || checklist != e.ChecklistJson;

        // Começou a preencher uma etapa pendente: passa para "em andamento" sozinha
        var status = dto.Status == StudioEtapaStatus.Pendente && e.Status == StudioEtapaStatus.Pendente && mexeu
            ? StudioEtapaStatus.EmAndamento
            : dto.Status;
        if (status != e.Status)
            e.DtConclusao = status == StudioEtapaStatus.Concluida ? DateTime.UtcNow : null;

        e.Status = status;
        e.Instrucoes = StudioConfiguracaoService.Limpar(dto.Instrucoes);
        e.Conteudo = conteudo;
        e.ChecklistJson = checklist;
        e.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return Mapear(e);
    }

    /// <summary>Etapa só deste vídeo, colocada no fim da fase escolhida.</summary>
    public async Task<StudioEtapaDTO> CriarEtapaAsync(Guid usuarioId, Guid producaoId, StudioEtapaCriarDTO dto)
    {
        if (!Enum.IsDefined(dto.Fase)) throw new ArgumentException("Fase inválida.");
        var p = await _context.StudioProducoes.Include(x => x.Etapas).FirstOrDefaultAsync(x => x.Id == producaoId && x.UsuarioId == usuarioId)
            ?? throw NaoEncontrado(producaoId);

        var anterior = p.Etapas.Where(e => e.Fase <= dto.Fase).Select(e => e.Ordem).DefaultIfEmpty(0).Max();
        foreach (var e in p.Etapas.Where(e => e.Ordem > anterior)) e.Ordem++;
        var nova = new StudioEtapa
        {
            ProducaoId = p.Id,
            Tipo = StudioEtapaTipo.Personalizada,
            Fase = dto.Fase,
            Ordem = anterior + 1,
            Nome = dto.Nome.Trim()
        };
        _context.StudioEtapas.Add(nova);
        await _context.SaveChangesAsync();
        return Mapear(nova);
    }

    public async Task ExcluirEtapaAsync(Guid usuarioId, Guid id)
    {
        var e = await ObterEtapaAsync(usuarioId, id);
        if (e.Tipo != StudioEtapaTipo.Personalizada)
            throw new ArgumentException("Só etapas criadas por você podem ser excluídas. Marque esta como \"não se aplica\".");
        e.Ativo = false;
        e.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    private async Task<StudioEtapa> ObterEtapaAsync(Guid usuarioId, Guid id) =>
        await _context.StudioEtapas.FirstOrDefaultAsync(x => x.Id == id && x.Producao.UsuarioId == usuarioId)
        ?? throw new ArgumentException($"Etapa com ID {id} não encontrada.");

    // ── Apoio ───────────────────────────────────────────────────────────────

    private static ArgumentException NaoEncontrado(Guid id) => new($"Vídeo com ID {id} não encontrado.");

    private static T Resumir<T>(T dto, StudioProducao p, IEnumerable<StudioEtapa> etapas) where T : StudioProducaoResumoDTO
    {
        var lista = etapas.OrderBy(e => e.Ordem).ToList();
        var valem = lista.Where(e => e.Status != StudioEtapaStatus.Pulada).ToList();
        var pendentes = valem.Where(e => e.Status != StudioEtapaStatus.Concluida).ToList();
        var atual = pendentes.FirstOrDefault();

        dto.Id = p.Id;
        dto.Titulo = p.Titulo;
        dto.Local = p.Local;
        dto.Prioridade = p.Prioridade;
        dto.DataGravacao = p.DataGravacao;
        dto.DataPublicacao = p.DataPublicacao;
        dto.UrlYoutube = p.UrlYoutube;
        dto.Arquivada = p.Arquivada;
        dto.DtCriacao = p.DtCriacao;
        dto.TotalEtapas = valem.Count;
        dto.EtapasProntas = valem.Count(e => e.Status == StudioEtapaStatus.Concluida);
        dto.EtapaAtual = atual?.Nome;
        dto.FaseAtual = atual?.Fase;
        dto.GravacaoPendente = lista.Any(e => e.Tipo == StudioEtapaTipo.Gravacao)
            ? pendentes.Any(e => e.Tipo == StudioEtapaTipo.Gravacao)
            : pendentes.Any(e => e.Fase == StudioFase.Planejamento);
        return dto;
    }

    private static StudioEtapaDTO Mapear(StudioEtapa e) => new()
    {
        Id = e.Id,
        ModeloId = e.ModeloId,
        Tipo = e.Tipo,
        Fase = e.Fase,
        Ordem = e.Ordem,
        Nome = e.Nome,
        Status = e.Status,
        Instrucoes = e.Instrucoes,
        Conteudo = e.Conteudo,
        Checklist = string.IsNullOrEmpty(e.ChecklistJson)
            ? new()
            : JsonSerializer.Deserialize<List<StudioChecklistItemDTO>>(e.ChecklistJson, Json) ?? new(),
        DtConclusao = e.DtConclusao
    };

    private static StudioMetadadosDTO MapearMetadados(StudioProducao p) => new()
    {
        Titulo = p.YtTitulo,
        Descricao = p.YtDescricao,
        Capitulos = p.YtCapitulos,
        Tags = p.YtTags,
        Hashtags = p.YtHashtags,
        ComentarioFixado = p.YtComentarioFixado
    };

    private static string? GravarChecklist(IEnumerable<StudioChecklistItemDTO> itens)
    {
        var lista = itens.Select(i => new StudioChecklistItemDTO { Texto = i.Texto.Trim(), Feito = i.Feito }).Where(i => i.Texto.Length > 0).ToList();
        return lista.Count == 0 ? null : JsonSerializer.Serialize(lista, Json);
    }
}
