using Cultiva.API.Application.DTOs.Studio;
using Cultiva.API.Domain.Entities.Studio;
using Cultiva.API.Domain.Enums;
using Cultiva.API.Infrastructure.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>Gravações importadas, clipes e transcrições.</summary>
public class StudioGravacaoService
{
    /// <summary>Até esta % de fala o clipe é tratado como sem fala (B-roll/transição).</summary>
    public const decimal LimiteSemFala = 15m;

    private readonly CultivaDbContext _context;
    private readonly StudioIdeiaService _ideias;
    private readonly StudioTarefaService _tarefas;
    private readonly ILogger<StudioGravacaoService> _logger;

    public StudioGravacaoService(CultivaDbContext context, StudioIdeiaService ideias, StudioTarefaService tarefas, ILogger<StudioGravacaoService> logger)
    {
        _context = context;
        _ideias = ideias;
        _tarefas = tarefas;
        _logger = logger;
    }

    // ── Usuário ─────────────────────────────────────────────────────────────

    public async Task<StudioGravacaoDTO> CriarAsync(Guid usuarioId, Guid ideiaId, StudioGravacaoCriarDTO dto)
    {
        var caminho = (dto.CaminhoPasta ?? "").Trim().Trim('"').TrimEnd('\\', '/');
        if (caminho.Length < 3)
            throw new ArgumentException("Informe o caminho da pasta (ex.: D:\\Gravacoes\\Sao Benedito).");
        if (caminho.Length > 500)
            throw new ArgumentException("O caminho da pasta é longo demais.");

        var ideia = await _ideias.ObterDoUsuarioAsync(usuarioId, ideiaId);

        var repetida = await _context.StudioGravacoes.AnyAsync(g => g.IdeiaId == ideiaId && g.CaminhoPasta == caminho);
        if (repetida)
            throw new ArgumentException("Esta pasta já foi importada nesta ideia. Use 'Reprocessar' se quiser ler de novo.");

        var gravacao = new StudioGravacao
        {
            IdeiaId = ideia.Id,
            CaminhoPasta = caminho,
            Status = StudioGravacaoStatus.Pendente,
            Mensagem = "Aguardando o agente do Studio...",
            DtCriacao = DateTime.UtcNow,
            Ativo = true
        };
        _context.StudioGravacoes.Add(gravacao);
        _tarefas.Enfileirar(usuarioId, StudioTarefaTipo.Importar, gravacao.Id,
            new { gravacaoId = gravacao.Id, caminhoPasta = caminho, transcrever = true });
        await _context.SaveChangesAsync();

        _logger.LogInformation("Gravação {GravacaoId} criada na ideia {IdeiaId}: {Caminho}", gravacao.Id, ideiaId, caminho);
        return (await ListarAsync(usuarioId, ideiaId)).First(g => g.Id == gravacao.Id);
    }

    public async Task<List<StudioGravacaoDTO>> ListarAsync(Guid usuarioId, Guid ideiaId)
    {
        await _ideias.ObterDoUsuarioAsync(usuarioId, ideiaId);
        var gravacoes = await _context.StudioGravacoes.AsNoTracking()
            .Where(g => g.IdeiaId == ideiaId)
            .OrderBy(g => g.DtCriacao)
            .ToListAsync();

        var ids = gravacoes.Select(g => g.Id).ToList();
        var ativas = await _context.StudioTarefas.AsNoTracking()
            .Where(t => ids.Contains(t.ReferenciaId)
                && (t.Status == StudioTarefaStatus.Pendente || t.Status == StudioTarefaStatus.EmExecucao))
            .ToListAsync();

        return gravacoes.Select(g => new StudioGravacaoDTO
        {
            Id = g.Id,
            IdeiaId = g.IdeiaId,
            CaminhoPasta = g.CaminhoPasta,
            Status = g.Status,
            Mensagem = g.Mensagem,
            TotalClipes = g.TotalClipes,
            DuracaoTotalSeg = g.DuracaoTotalSeg,
            DtCriacao = g.DtCriacao,
            TarefaAtiva = ativas.Where(t => t.ReferenciaId == g.Id).OrderByDescending(t => t.DtCriacao)
                .Select(StudioTarefaService.Mapear).FirstOrDefault()
        }).ToList();
    }

    /// <summary>Lê a pasta e transcreve de novo (arquivos novos entram, os já transcritos ficam).</summary>
    public async Task ReprocessarAsync(Guid usuarioId, Guid gravacaoId, bool retranscrever)
    {
        var g = await ObterDoUsuarioAsync(usuarioId, gravacaoId);
        var ocupada = await _context.StudioTarefas.AnyAsync(t => t.ReferenciaId == g.Id
            && (t.Status == StudioTarefaStatus.Pendente || t.Status == StudioTarefaStatus.EmExecucao));
        if (ocupada)
            throw new InvalidOperationException("Esta gravação já tem uma tarefa na fila.");

        g.Status = StudioGravacaoStatus.Pendente;
        g.Mensagem = "Aguardando o agente do Studio...";
        _tarefas.Enfileirar(usuarioId, StudioTarefaTipo.Importar, g.Id,
            new { gravacaoId = g.Id, caminhoPasta = g.CaminhoPasta, transcrever = true, retranscrever });
        await _context.SaveChangesAsync();
    }

    public async Task ExcluirAsync(Guid usuarioId, Guid gravacaoId)
    {
        var g = await ObterDoUsuarioAsync(usuarioId, gravacaoId);
        var ids = await _context.StudioClipes.Where(c => c.GravacaoId == g.Id).Select(c => c.Id).ToListAsync();
        var emUso = await _context.StudioSequenciaItens.AnyAsync(s => ids.Contains(s.ClipeId));
        if (emUso)
            throw new InvalidOperationException("Há clipes desta gravação na sequência de algum vídeo. Tire-os da sequência antes.");

        var agora = DateTime.UtcNow;
        g.Ativo = false;
        g.DtAtualizacao = agora;
        await _context.StudioClipes.Where(c => c.GravacaoId == g.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Ativo, false).SetProperty(c => c.DtAtualizacao, agora));
        await _context.SaveChangesAsync();
    }

    public async Task<List<StudioClipeDTO>> ListarClipesAsync(Guid usuarioId, Guid ideiaId)
    {
        await _ideias.ObterDoUsuarioAsync(usuarioId, ideiaId);
        var clipes = await _context.StudioClipes.AsNoTracking()
            .Where(c => c.Gravacao.IdeiaId == ideiaId)
            .OrderBy(c => c.Gravacao.DtCriacao).ThenBy(c => c.Ordem)
            .Select(c => new
            {
                Clipe = c,
                Previa = c.Trechos.OrderBy(t => t.Ordem).Select(t => t.Texto).FirstOrDefault()
            })
            .ToListAsync();

        return clipes.Select(x =>
        {
            var dto = new StudioClipeDTO();
            Preencher(dto, x.Clipe);
            dto.Previa = x.Previa is { Length: > 140 } p ? p[..140] + "…" : x.Previa;
            return dto;
        }).ToList();
    }

    public async Task<StudioClipeDetalheDTO> ObterClipeAsync(Guid usuarioId, Guid clipeId)
    {
        var c = await _context.StudioClipes.AsNoTracking()
            .Include(x => x.Trechos)
            .FirstOrDefaultAsync(x => x.Id == clipeId && x.Gravacao.Ideia.UsuarioId == usuarioId)
            ?? throw new ArgumentException($"Clipe com ID {clipeId} não encontrado.");

        var dto = new StudioClipeDetalheDTO
        {
            Palavras = StudioDecupagem.LerPalavras(c.PalavrasJson),
            Trechos = c.Trechos.OrderBy(t => t.Ordem).Select(t => new StudioTrechoDTO
            {
                Id = t.Id,
                Ordem = t.Ordem,
                Inicio = t.Inicio,
                Fim = t.Fim,
                Texto = t.Texto,
                GrupoRepeticao = t.GrupoRepeticao,
                MelhorDoGrupo = t.MelhorDoGrupo
            }).ToList()
        };
        Preencher(dto, c);
        return dto;
    }

    public async Task<StudioClipeDTO> AtualizarClipeAsync(Guid usuarioId, Guid clipeId, StudioClipeAtualizarDTO dto)
    {
        if (!Enum.IsDefined(dto.Classificacao))
            throw new ArgumentException("Classificação inválida.");
        if (dto.Nota is < 1 or > 5)
            throw new ArgumentException("A nota vai de 1 a 5.");

        var c = await _context.StudioClipes
            .FirstOrDefaultAsync(x => x.Id == clipeId && x.Gravacao.Ideia.UsuarioId == usuarioId)
            ?? throw new ArgumentException($"Clipe com ID {clipeId} não encontrado.");

        c.Classificacao = dto.Classificacao;
        c.Nota = dto.Nota;
        c.Observacao = StudioIdeiaService.Limpar(dto.Observacao) is { } o && o.Length > 500 ? o[..500] : StudioIdeiaService.Limpar(dto.Observacao);
        c.DtAtualizacao = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var resultado = new StudioClipeDTO();
        Preencher(resultado, c);
        return resultado;
    }

    // ── Agente ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Registra os arquivos encontrados na pasta. Arquivos já conhecidos (mesmo caminho) mantêm o ID.
    /// Devolve o ID de cada um, na ordem de gravação.
    /// </summary>
    public async Task<List<AgenteClipeRegistradoDTO>> RegistrarClipesAsync(Guid usuarioId, Guid gravacaoId, List<AgenteClipeDTO> arquivos)
    {
        var g = await ObterDoUsuarioAsync(usuarioId, gravacaoId);
        var existentes = await _context.StudioClipes.Where(c => c.GravacaoId == g.Id).ToListAsync();

        var ordenados = arquivos
            .Where(a => !string.IsNullOrWhiteSpace(a.CaminhoRelativo))
            .OrderBy(a => a.DtGravacao ?? DateTime.MaxValue)
            .ThenBy(a => a.CaminhoRelativo, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var resultado = new List<AgenteClipeRegistradoDTO>();
        for (var k = 0; k < ordenados.Count; k++)
        {
            var a = ordenados[k];
            var c = existentes.FirstOrDefault(x => string.Equals(x.CaminhoRelativo, a.CaminhoRelativo, StringComparison.OrdinalIgnoreCase));
            if (c is null)
            {
                c = new StudioClipe
                {
                    GravacaoId = g.Id,
                    CaminhoRelativo = Cortar(a.CaminhoRelativo, 500),
                    DtCriacao = DateTime.UtcNow,
                    Ativo = true,
                    Classificacao = StudioClipeClassificacao.Fala
                };
                _context.StudioClipes.Add(c);
            }
            c.Ativo = true;
            c.NomeArquivo = Cortar(string.IsNullOrWhiteSpace(a.NomeArquivo) ? Path.GetFileName(a.CaminhoRelativo) : a.NomeArquivo, 260);
            c.Ordem = k + 1;
            c.DuracaoSeg = Math.Round(a.DuracaoSeg, 3);
            c.Largura = a.Largura;
            c.Altura = a.Altura;
            c.Fps = Math.Round(a.Fps, 3);
            c.DtGravacao = a.DtGravacao;
            resultado.Add(new AgenteClipeRegistradoDTO { Id = c.Id, CaminhoRelativo = c.CaminhoRelativo, Transcrito = c.Transcrito });
        }

        g.TotalClipes = resultado.Count;
        g.DuracaoTotalSeg = ordenados.Sum(a => Math.Round(a.DuracaoSeg, 3));
        await _context.SaveChangesAsync();
        return resultado;
    }

    /// <summary>Guarda a transcrição, monta as frases, classifica o clipe e refaz as repetições da gravação.</summary>
    public async Task SalvarTranscricaoAsync(Guid usuarioId, Guid clipeId, AgenteTranscricaoDTO dto)
    {
        var c = await _context.StudioClipes
            .Include(x => x.Trechos)
            .FirstOrDefaultAsync(x => x.Id == clipeId && x.Gravacao.Ideia.UsuarioId == usuarioId)
            ?? throw new ArgumentException($"Clipe com ID {clipeId} não encontrado.");

        var palavras = dto.Palavras
            .Where(p => !string.IsNullOrWhiteSpace(p.T) && p.F >= p.I)
            .OrderBy(p => p.I)
            .ToList();

        c.PalavrasJson = StudioDecupagem.GravarPalavras(palavras);
        c.Transcrito = true;
        c.ProporcaoFala = StudioDecupagem.ProporcaoFala(palavras, c.DuracaoSeg);
        // Só classifica automaticamente o que o usuário ainda não descartou
        if (c.Classificacao != StudioClipeClassificacao.Descartado)
            c.Classificacao = c.ProporcaoFala <= LimiteSemFala ? StudioClipeClassificacao.SemFala : StudioClipeClassificacao.Fala;
        c.DtAtualizacao = DateTime.UtcNow;

        _context.StudioTrechos.RemoveRange(c.Trechos);
        foreach (var f in StudioDecupagem.MontarFrases(palavras))
        {
            _context.StudioTrechos.Add(new StudioTrecho
            {
                ClipeId = c.Id,
                Ordem = f.Ordem,
                Inicio = Math.Round((decimal)f.Inicio, 3),
                Fim = Math.Round((decimal)f.Fim, 3),
                Texto = f.Texto.Length > 2000 ? f.Texto[..2000] : f.Texto,
                DtCriacao = DateTime.UtcNow,
                Ativo = true
            });
        }
        await _context.SaveChangesAsync();
        await RecalcularRepeticoesAsync(c.GravacaoId);
    }

    /// <summary>As repetições podem atravessar clipes vizinhos: recalcula a gravação inteira.</summary>
    public async Task RecalcularRepeticoesAsync(Guid gravacaoId)
    {
        var trechos = await _context.StudioTrechos
            .Where(t => t.Clipe.GravacaoId == gravacaoId && t.Clipe.Ativo)
            .Select(t => new { Trecho = t, t.Clipe.Ordem })
            .ToListAsync();

        var ordenados = trechos.OrderBy(x => x.Ordem).ThenBy(x => x.Trecho.Ordem).ToList();
        var grupos = StudioDecupagem.DetectarRepeticoes(
            ordenados.Select(x => new StudioDecupagem.FraseGravacao(x.Trecho.Id, x.Ordem, x.Trecho.Texto)).ToList());

        foreach (var x in ordenados)
        {
            if (grupos.TryGetValue(x.Trecho.Id, out var g))
            {
                x.Trecho.GrupoRepeticao = g.Grupo;
                x.Trecho.MelhorDoGrupo = g.Melhor;
            }
            else
            {
                x.Trecho.GrupoRepeticao = null;
                x.Trecho.MelhorDoGrupo = false;
            }
        }
        await _context.SaveChangesAsync();
    }

    // ── Apoio ───────────────────────────────────────────────────────────────

    private async Task<StudioGravacao> ObterDoUsuarioAsync(Guid usuarioId, Guid gravacaoId) =>
        await _context.StudioGravacoes.FirstOrDefaultAsync(g => g.Id == gravacaoId && g.Ideia.UsuarioId == usuarioId)
        ?? throw new ArgumentException($"Gravação com ID {gravacaoId} não encontrada.");

    private static string Cortar(string s, int max) => s.Length <= max ? s : s[..max];

    private static void Preencher(StudioClipeDTO dto, StudioClipe c)
    {
        dto.Id = c.Id;
        dto.GravacaoId = c.GravacaoId;
        dto.NomeArquivo = c.NomeArquivo;
        dto.Ordem = c.Ordem;
        dto.DuracaoSeg = c.DuracaoSeg;
        dto.Largura = c.Largura;
        dto.Altura = c.Altura;
        dto.Fps = c.Fps;
        dto.DtGravacao = c.DtGravacao;
        dto.Classificacao = c.Classificacao;
        dto.ProporcaoFala = c.ProporcaoFala;
        dto.Nota = c.Nota;
        dto.Observacao = c.Observacao;
        dto.Transcrito = c.Transcrito;
    }
}
