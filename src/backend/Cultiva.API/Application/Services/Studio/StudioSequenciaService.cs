using System.Text;
using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Domain.Entities.Studio;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>Montagem (sequência) de um vídeo, exportação para o CapCut e shorts sugeridos.</summary>
public class StudioSequenciaService
{
    private readonly CultivaDbContext _context;
    private readonly StudioTarefaService _tarefas;
    private readonly StudioConfiguracaoService _config;
    private readonly ILogger<StudioSequenciaService> _logger;

    public StudioSequenciaService(CultivaDbContext context, StudioTarefaService tarefas, StudioConfiguracaoService config, ILogger<StudioSequenciaService> logger)
    {
        _context = context;
        _tarefas = tarefas;
        _config = config;
        _logger = logger;
    }

    public async Task<List<StudioSequenciaItemDTO>> ObterAsync(Guid usuarioId, Guid videoId)
    {
        await ObterVideoAsync(usuarioId, videoId);
        var itens = await _context.StudioSequenciaItens.AsNoTracking()
            .Include(s => s.Clipe)
            .Where(s => s.VideoId == videoId)
            .OrderBy(s => s.Ordem)
            .ToListAsync();
        return itens.Select(Mapear).ToList();
    }

    /// <summary>Substitui a sequência inteira pela lista enviada (na ordem da lista).</summary>
    public async Task<List<StudioSequenciaItemDTO>> SalvarAsync(Guid usuarioId, Guid videoId, List<StudioSequenciaItemDTO> itens)
    {
        var video = await ObterVideoAsync(usuarioId, videoId);
        if (itens.Count > 500)
            throw new ArgumentException("Sequência grande demais (máximo de 500 trechos).");

        var idsClipes = itens.Select(i => i.ClipeId).Distinct().ToList();
        var clipes = await _context.StudioClipes
            .Where(c => idsClipes.Contains(c.Id) && c.Gravacao.IdeiaId == video.IdeiaId)
            .ToDictionaryAsync(c => c.Id);

        var atuais = await _context.StudioSequenciaItens.Where(s => s.VideoId == videoId).ToListAsync();
        _context.StudioSequenciaItens.RemoveRange(atuais);

        var ordem = 0;
        foreach (var dto in itens)
        {
            if (!clipes.TryGetValue(dto.ClipeId, out var clipe))
                throw new ArgumentException("Há um trecho de clipe que não pertence a esta ideia.");
            if (!Enum.IsDefined(dto.Papel))
                throw new ArgumentException("Papel inválido.");

            var inicio = Math.Max(0, dto.Inicio);
            var fim = clipe.DuracaoSeg > 0 ? Math.Min(clipe.DuracaoSeg, dto.Fim) : dto.Fim;
            if (fim - inicio < 0.1m)
                throw new ArgumentException($"Trecho de \"{clipe.NomeArquivo}\" com duração inválida.");

            var cortes = dto.Cortes
                .Where(c => c is { Length: 2 } && c[1] > c[0])
                .Select(c => new[] { Math.Max(inicio, c[0]), Math.Min(fim, c[1]) })
                .Where(c => c[1] > c[0]);

            _context.StudioSequenciaItens.Add(new StudioSequenciaItem
            {
                VideoId = videoId,
                ClipeId = clipe.Id,
                Ordem = ++ordem,
                Inicio = Math.Round(inicio, 3),
                Fim = Math.Round(fim, 3),
                CortesJson = StudioDecupagem.GravarCortes(cortes),
                Papel = dto.Papel,
                EnquadramentoX = dto.EnquadramentoX is { } e ? Math.Clamp(Math.Round(e, 3), 0, 1) : null,
                Rotulo = StudioIdeiaService.Limpar(dto.Rotulo) is { } r && r.Length > 60 ? r[..60] : StudioIdeiaService.Limpar(dto.Rotulo),
                DtCriacao = DateTime.UtcNow,
                Ativo = true
            });
        }

        if (itens.Count > 0 && video.Status is StudioVideoStatus.Planejamento or StudioVideoStatus.Gravado)
            video.Status = StudioVideoStatus.Decupagem;
        video.DtAtualizacao = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return await ObterAsync(usuarioId, videoId);
    }

    /// <summary>Monta tudo o que o agente precisa para renderizar e põe na fila.</summary>
    public async Task<StudioTarefaDTO> ExportarAsync(Guid usuarioId, Guid videoId, StudioExportarDTO dto)
    {
        var video = await ObterVideoAsync(usuarioId, videoId);
        var itens = await _context.StudioSequenciaItens.AsNoTracking()
            .Include(s => s.Clipe).ThenInclude(c => c.Gravacao)
            .Where(s => s.VideoId == videoId)
            .OrderBy(s => s.Ordem)
            .ToListAsync();
        if (itens.Count == 0)
            throw new InvalidOperationException("A sequência está vazia. Adicione trechos na aba Decupagem.");

        var ocupado = await _context.StudioTarefas.AnyAsync(t => t.ReferenciaId == videoId && t.Tipo == StudioTarefaTipo.Exportar
            && (t.Status == StudioTarefaStatus.Pendente || t.Status == StudioTarefaStatus.EmExecucao));
        if (ocupado)
            throw new InvalidOperationException("Já existe uma exportação deste vídeo na fila.");

        var vertical = video.Proporcao == StudioProporcao.Vertical9x16;
        var slug = StudioDecupagem.Slug(video.Titulo);
        var pastaDestino = $@"{itens[0].Clipe.Gravacao.CaminhoPasta}\_studio\export\{slug}";

        var montagem = new StringBuilder();
        montagem.AppendLine($"{video.Titulo}");
        montagem.AppendLine($"{(video.Tipo == StudioVideoTipo.Short ? "Short" : "Vídeo longo")} · {(vertical ? "vertical 9:16" : "horizontal 16:9")} · exportado em {DateTime.Now:dd/MM/yyyy HH:mm}");
        montagem.AppendLine();

        var itensAgente = new List<object>();
        var legenda = new List<StudioDecupagem.PedacoLegenda>();
        var palavrasPorClipe = new Dictionary<Guid, List<StudioPalavraDTO>>();
        decimal acumulado = 0;
        var marcou30 = false;

        foreach (var s in itens)
        {
            var mantidos = StudioDecupagem.TrechosMantidos(s.Inicio, s.Fim, StudioDecupagem.LerCortes(s.CortesJson));
            if (mantidos.Count == 0) continue;

            var duracao = mantidos.Sum(m => m.Fim - m.Ini);
            var papel = s.Papel switch
            {
                StudioPapel.Hook => "hook",
                StudioPapel.Transicao => "transicao",
                StudioPapel.Finalizacao => "final",
                _ => "corpo"
            };
            var rotulo = StudioDecupagem.Slug(s.Rotulo ?? Path.GetFileNameWithoutExtension(s.Clipe.NomeArquivo), 30);
            var arquivo = $"{itensAgente.Count + 1:00}_{papel}_{rotulo}.mp4";

            itensAgente.Add(new
            {
                ordem = itensAgente.Count + 1,
                arquivo,
                clipeId = s.ClipeId,
                origem = $@"{s.Clipe.Gravacao.CaminhoPasta}\{s.Clipe.CaminhoRelativo}",
                manter = mantidos.Select(m => new[] { m.Ini, m.Fim }).ToList(),
                largura = s.Clipe.Largura,
                altura = s.Clipe.Altura,
                enquadramentoX = s.EnquadramentoX ?? 0.5m
            });

            montagem.AppendLine($"{arquivo,-48} {StudioDecupagem.FormatarDuracao(duracao),7}   começa em {StudioDecupagem.FormatarDuracao(acumulado)}");
            acumulado += duracao;
            if (!marcou30 && acumulado >= 30)
            {
                montagem.AppendLine($"{"   ↑ aqui terminam os primeiros 30 segundos",-48}");
                marcou30 = true;
            }

            if (dto.GerarSrt)
            {
                if (!palavrasPorClipe.TryGetValue(s.ClipeId, out var palavras))
                    palavrasPorClipe[s.ClipeId] = palavras = StudioDecupagem.LerPalavras(s.Clipe.PalavrasJson);
                legenda.AddRange(mantidos.Select(m => new StudioDecupagem.PedacoLegenda(m.Ini, m.Fim, palavras)));
            }
        }

        if (itensAgente.Count == 0)
            throw new InvalidOperationException("Todos os trechos da sequência foram cortados por inteiro.");

        montagem.AppendLine();
        montagem.AppendLine($"Duração total: {StudioDecupagem.FormatarDuracao(acumulado)} em {itensAgente.Count} clipes.");
        montagem.AppendLine("No CapCut: importe a pasta, selecione todos os clipes e arraste para a timeline (entram na ordem do nome).");

        var arquivosTexto = new List<object> { new { nome = "montagem.txt", conteudo = montagem.ToString() } };
        if (dto.GerarSrt)
            arquivosTexto.Add(new { nome = "legenda-aproximada.srt", conteudo = StudioDecupagem.GerarSrt(legenda) });

        var tarefa = _tarefas.Enfileirar(usuarioId, StudioTarefaTipo.Exportar, videoId, new
        {
            videoId,
            titulo = video.Titulo,
            pastaDestino,
            vertical,
            normalizarVolume = dto.NormalizarVolume,
            itens = itensAgente,
            arquivosTexto
        });
        await _context.SaveChangesAsync();

        _logger.LogInformation("Exportação do vídeo {VideoId} na fila ({Itens} clipes, {Duracao}s)", videoId, itensAgente.Count, acumulado);
        return StudioTarefaService.Mapear(tarefa);
    }

    /// <summary>Cria um short a partir de uma sugestão: vídeo novo + um trecho já limpo de silêncios e repetições.</summary>
    public async Task<StudioVideoResponseDTO> AceitarShortAsync(Guid usuarioId, Guid videoOrigemId, StudioShortAceitarDTO dto, StudioVideoService videos)
    {
        var origem = await ObterVideoAsync(usuarioId, videoOrigemId);
        var clipe = await _context.StudioClipes.Include(c => c.Trechos)
            .FirstOrDefaultAsync(c => c.Id == dto.ClipeId && c.Gravacao.IdeiaId == origem.IdeiaId)
            ?? throw new ArgumentException("O clipe da sugestão não pertence a esta ideia.");

        var titulo = string.IsNullOrWhiteSpace(dto.Titulo) ? $"Short: {origem.Titulo}" : dto.Titulo.Trim();
        var novo = await videos.CriarAsync(usuarioId, origem.IdeiaId, new StudioVideoCriarDTO
        {
            Tipo = StudioVideoTipo.Short,
            Titulo = titulo.Length > 200 ? titulo[..200] : titulo,
            VideoOrigemId = origem.Tipo == StudioVideoTipo.Longo ? origem.Id : null,
            Proporcao = StudioProporcao.Vertical9x16
        });

        var inicio = Math.Max(0, dto.Inicio);
        var fim = Math.Min(clipe.DuracaoSeg, dto.Fim);
        var cortes = await CortesAutomaticosAsync(usuarioId, clipe, inicio, fim);

        await SalvarAsync(usuarioId, novo.Id, new List<StudioSequenciaItemDTO>
        {
            new()
            {
                ClipeId = clipe.Id,
                Inicio = inicio,
                Fim = fim,
                Cortes = cortes,
                Papel = StudioPapel.Corpo,
                EnquadramentoX = 0.5m,
                Rotulo = StudioDecupagem.Slug(titulo, 30)
            }
        });
        return await videos.ObterAsync(usuarioId, novo.Id);
    }

    /// <summary>Silêncios + tentativas descartadas de falas repetidas dentro da janela.</summary>
    public async Task<List<decimal[]>> CortesAutomaticosAsync(Guid usuarioId, StudioClipe clipe, decimal inicio, decimal fim)
    {
        var config = await _config.ObterOuCriarAsync(usuarioId);
        var palavras = StudioDecupagem.LerPalavras(clipe.PalavrasJson);
        var cortes = StudioDecupagem.CortesDeSilencio(palavras, inicio, fim, config.LimiarSilencio, config.Respiro);
        cortes.AddRange(clipe.Trechos
            .Where(t => t.GrupoRepeticao is not null && !t.MelhorDoGrupo && t.Fim > inicio && t.Inicio < fim)
            .Select(t => (Math.Max(inicio, t.Inicio - config.Respiro), Math.Min(fim, t.Fim + config.Respiro))));
        return StudioDecupagem.Mesclar(cortes).Select(c => new[] { c.Ini, c.Fim }).ToList();
    }

    /// <summary>Apaga proxies, capas e exportações das gravações da ideia (os originais nunca são tocados).</summary>
    public async Task<StudioTarefaDTO> LimparAsync(Guid usuarioId, Guid ideiaId)
    {
        var pastas = await _context.StudioGravacoes.AsNoTracking()
            .Where(g => g.IdeiaId == ideiaId && g.Ideia.UsuarioId == usuarioId)
            .Select(g => g.CaminhoPasta)
            .Distinct()
            .ToListAsync();
        if (pastas.Count == 0)
            throw new InvalidOperationException("Esta ideia não tem gravações importadas.");

        var tarefa = _tarefas.Enfileirar(usuarioId, StudioTarefaTipo.Limpar, ideiaId, new { pastas });
        await _context.SaveChangesAsync();
        return StudioTarefaService.Mapear(tarefa);
    }

    private async Task<StudioVideo> ObterVideoAsync(Guid usuarioId, Guid videoId) =>
        await _context.StudioVideos.FirstOrDefaultAsync(v => v.Id == videoId && v.Ideia.UsuarioId == usuarioId)
        ?? throw new ArgumentException($"Vídeo com ID {videoId} não encontrado.");

    private static StudioSequenciaItemDTO Mapear(StudioSequenciaItem s) => new()
    {
        Id = s.Id,
        ClipeId = s.ClipeId,
        Ordem = s.Ordem,
        Inicio = s.Inicio,
        Fim = s.Fim,
        Cortes = StudioDecupagem.LerCortes(s.CortesJson),
        Papel = s.Papel,
        EnquadramentoX = s.EnquadramentoX,
        Rotulo = s.Rotulo,
        ClipeNome = s.Clipe?.NomeArquivo,
        ClipeLargura = s.Clipe?.Largura ?? 0,
        ClipeAltura = s.Clipe?.Altura ?? 0
    };
}
