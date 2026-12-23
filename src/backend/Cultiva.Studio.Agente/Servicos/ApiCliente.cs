using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cultiva.Studio.Agente.Servicos;

/// <summary>Conversa com a API do Cultiva (endpoints /studio-agente), autenticado pelo token.</summary>
public class ApiCliente
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(100) };

    public string? ApiUrl { get; private set; }
    public bool Configurado => ApiUrl is not null && _http.DefaultRequestHeaders.Contains("X-Studio-Token");

    public void Configurar(string apiUrl, string token)
    {
        ApiUrl = apiUrl.TrimEnd('/') + "/";
        _http.DefaultRequestHeaders.Remove("X-Studio-Token");
        _http.DefaultRequestHeaders.Add("X-Studio-Token", token.Trim());
        _http.DefaultRequestHeaders.UserAgent.Clear();
        _http.DefaultRequestHeaders.UserAgent.ParseAdd($"CultivaStudioAgente/{Versao}");
    }

    public static string Versao => typeof(ApiCliente).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";

    public Task SinalAsync(bool partida, CancellationToken ct) =>
        EnviarAsync(HttpMethod.Post, $"studio-agente/sinal?partida={partida.ToString().ToLowerInvariant()}",
            new { nomeMaquina = Environment.MachineName, versao = Versao }, ct);

    public async Task<TarefaAgente?> ProximaTarefaAsync(CancellationToken ct)
    {
        using var r = await _http.GetAsync(Url("studio-agente/proxima-tarefa"), ct);
        if (r.StatusCode == HttpStatusCode.NoContent) return null;
        await GarantirSucessoAsync(r, ct);
        return await r.Content.ReadFromJsonAsync<TarefaAgente>(Json, ct);
    }

    /// <summary>Devolve false se o usuário cancelou a tarefa no site.</summary>
    public async Task<bool> ProgressoAsync(Guid tarefaId, int progresso, string mensagem, CancellationToken ct)
    {
        using var r = await _http.PostAsJsonAsync(Url($"studio-agente/tarefas/{tarefaId}/progresso"),
            new { progresso = (byte)Math.Clamp(progresso, 0, 100), mensagem }, Json, ct);
        await GarantirSucessoAsync(r, ct);
        var corpo = await r.Content.ReadFromJsonAsync<JsonElement>(Json, ct);
        return !corpo.TryGetProperty("continuar", out var c) || c.GetBoolean();
    }

    public Task ConcluirAsync(Guid tarefaId, bool sucesso, string mensagem, object? resultado, CancellationToken ct) =>
        EnviarAsync(HttpMethod.Post, $"studio-agente/tarefas/{tarefaId}/concluir", new { sucesso, mensagem, resultado }, ct);

    /// <summary>Envia as palavras com tempo. Precisa vir antes de concluir a tarefa.</summary>
    public Task EnviarTranscricaoAsync(Guid tarefaId, string arquivo, decimal duracaoSeg, List<Palavra> palavras, CancellationToken ct) =>
        EnviarAsync(HttpMethod.Post, $"studio-agente/tarefas/{tarefaId}/transcricao", new { arquivo, duracaoSeg, palavras }, ct);

    private async Task EnviarAsync(HttpMethod metodo, string rota, object corpo, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(metodo, Url(rota)) { Content = JsonContent.Create(corpo, options: Json) };
        using var r = await _http.SendAsync(req, ct);
        await GarantirSucessoAsync(r, ct);
    }

    private Uri Url(string rota) =>
        new(new Uri(ApiUrl ?? throw new InvalidOperationException("Agente sem endereço da API.")), rota);

    private static async Task GarantirSucessoAsync(HttpResponseMessage r, CancellationToken ct)
    {
        if (r.IsSuccessStatusCode) return;
        var texto = await r.Content.ReadAsStringAsync(ct);
        var mensagem = texto;
        try
        {
            var e = JsonSerializer.Deserialize<JsonElement>(texto);
            if (e.TryGetProperty("message", out var m)) mensagem = m.GetString() ?? texto;
        }
        catch { /* corpo não é JSON */ }

        if (r.StatusCode == HttpStatusCode.Unauthorized)
            throw new AcessoNegadoException(mensagem);
        throw new HttpRequestException($"API respondeu {(int)r.StatusCode}: {mensagem}", null, r.StatusCode);
    }
}

public class AcessoNegadoException(string mensagem) : Exception(mensagem);

// ── Contrato ────────────────────────────────────────────────────────────────

/// <summary>1 a 4 eram do Studio antigo (importar, transcrever clipes, exportar, limpar).</summary>
public enum TipoTarefa { TranscreverAudio = 5 }

public class TarefaAgente
{
    public Guid Id { get; set; }
    public TipoTarefa Tipo { get; set; }
    public Guid ReferenciaId { get; set; }
    public JsonElement? Parametros { get; set; }
}

public class Palavra
{
    public string T { get; set; } = "";
    public double I { get; set; }
    public double F { get; set; }
}

public class ParametrosTranscrever
{
    /// <summary>Pasta ou arquivo de áudio (ou vídeo) neste PC.</summary>
    public string Caminho { get; set; } = "";
}
