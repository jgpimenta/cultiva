using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace Cultiva.API.Infrastructure.ExternalServices.OpenAi;

/// <summary>
/// Configuração (seção "OpenAI"). A chave NÃO fica no appsettings:
///   dotnet user-secrets set "OpenAI:ApiKey" "sk-..."
/// ou variável de ambiente OpenAI__ApiKey no servidor.
/// </summary>
public class OpenAiOptions
{
    public const string Secao = "OpenAI";

    public string? ApiKey { get; set; }
    public string BaseUrl { get; set; } = "https://api.openai.com/v1/";

    /// <summary>Modelo para ler PDF, imagem e página (precisa aceitar arquivo e imagem).</summary>
    public string ModeloExtracao { get; set; } = "gpt-6-luna";

    /// <summary>Modelo para o "como chegar" (com busca na web).</summary>
    public string ModeloComoChegar { get; set; } = "gpt-6-luna";

    /// <summary>"minimal", "low", "medium", "high" ou vazio (modelos sem raciocínio, ex.: gpt-4.1-mini).</summary>
    public string? EsforcoRaciocinio { get; set; } = "low";

    /// <summary>Usa a ferramenta web_search no "como chegar" (informação atualizada, custa um pouco mais).</summary>
    public bool UsarBuscaWeb { get; set; } = true;

    public int TimeoutSegundos { get; set; } = 180;
}

/// <summary>Conteúdo enviado ao modelo: texto, PDF ou imagem.</summary>
public abstract record ConteudoIa
{
    public sealed record Texto(string Valor) : ConteudoIa;
    public sealed record Arquivo(string NomeArquivo, string ContentType, byte[] Bytes) : ConteudoIa;
}

/// <summary>Cliente mínimo da Responses API da OpenAI (sem SDK, via HttpClient).</summary>
public class OpenAiClient
{
    private readonly HttpClient _http;
    private readonly OpenAiOptions _opcoes;
    private readonly ILogger<OpenAiClient> _logger;

    public OpenAiClient(HttpClient http, IOptions<OpenAiOptions> opcoes, ILogger<OpenAiClient> logger)
    {
        _http = http;
        _opcoes = opcoes.Value;
        _logger = logger;
    }

    public bool Configurado => !string.IsNullOrWhiteSpace(_opcoes.ApiKey);

    /// <summary>Pede uma resposta em JSON que segue o schema (structured outputs, strict).</summary>
    public async Task<JsonElement> GerarJsonAsync(
        string instrucoes,
        IEnumerable<ConteudoIa> conteudo,
        string nomeSchema,
        JsonObject schema,
        CancellationToken ct = default)
    {
        var corpo = new JsonObject
        {
            ["model"] = _opcoes.ModeloExtracao,
            ["instructions"] = instrucoes,
            ["input"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["content"] = MontarConteudo(conteudo)
            }),
            ["text"] = new JsonObject
            {
                ["format"] = new JsonObject
                {
                    ["type"] = "json_schema",
                    ["name"] = nomeSchema,
                    ["strict"] = true,
                    ["schema"] = schema
                }
            }
        };
        AplicarRaciocinio(corpo);

        var texto = await EnviarAsync(corpo, ct);
        try
        {
            using var doc = JsonDocument.Parse(texto);
            return doc.RootElement.Clone();
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Resposta da IA não é JSON válido: {Texto}", texto);
            throw new InvalidOperationException("A IA devolveu uma resposta inválida. Tente de novo.");
        }
    }

    /// <summary>Pede uma resposta em texto livre. buscaWeb vazio = o que estiver em UsarBuscaWeb.</summary>
    public async Task<string> GerarTextoAsync(string instrucoes, string pergunta, CancellationToken ct = default, bool? buscaWeb = null)
    {
        var corpo = new JsonObject
        {
            ["model"] = _opcoes.ModeloComoChegar,
            ["instructions"] = instrucoes,
            ["input"] = pergunta
        };
        if (buscaWeb ?? _opcoes.UsarBuscaWeb)
            corpo["tools"] = new JsonArray(new JsonObject { ["type"] = "web_search" });
        AplicarRaciocinio(corpo);

        return (await EnviarAsync(corpo, ct)).Trim();
    }

    // -------------------------------------------------------------------------

    private void AplicarRaciocinio(JsonObject corpo)
    {
        if (!string.IsNullOrWhiteSpace(_opcoes.EsforcoRaciocinio))
            corpo["reasoning"] = new JsonObject { ["effort"] = _opcoes.EsforcoRaciocinio };
    }

    private static JsonArray MontarConteudo(IEnumerable<ConteudoIa> conteudo)
    {
        var partes = new JsonArray();
        foreach (var c in conteudo)
        {
            switch (c)
            {
                case ConteudoIa.Texto t:
                    partes.Add(new JsonObject { ["type"] = "input_text", ["text"] = t.Valor });
                    break;

                case ConteudoIa.Arquivo a when a.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase):
                    partes.Add(new JsonObject
                    {
                        ["type"] = "input_image",
                        ["image_url"] = $"data:{a.ContentType};base64,{Convert.ToBase64String(a.Bytes)}",
                        ["detail"] = "high"
                    });
                    break;

                case ConteudoIa.Arquivo a:
                    partes.Add(new JsonObject
                    {
                        ["type"] = "input_file",
                        ["filename"] = a.NomeArquivo,
                        ["file_data"] = $"data:{a.ContentType};base64,{Convert.ToBase64String(a.Bytes)}"
                    });
                    break;
            }
        }
        return partes;
    }

    /// <summary>Chama POST /responses e devolve o texto de saída do modelo.</summary>
    private async Task<string> EnviarAsync(JsonObject corpo, CancellationToken ct)
    {
        if (!Configurado)
            throw new InvalidOperationException(
                "A integração com IA não está configurada. Defina OpenAI:ApiKey (user-secrets ou variável de ambiente OpenAI__ApiKey).");

        using var req = new HttpRequestMessage(HttpMethod.Post, "responses")
        {
            Content = new StringContent(corpo.ToJsonString(), Encoding.UTF8, "application/json")
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _opcoes.ApiKey);

        using var resp = await _http.SendAsync(req, ct);
        var json = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
        {
            _logger.LogError("OpenAI respondeu {Status}: {Corpo}", (int)resp.StatusCode, json);
            var msg = (int)resp.StatusCode switch
            {
                401 => "A chave da OpenAI foi recusada. Confira OpenAI:ApiKey.",
                429 => "Limite ou saldo da OpenAI esgotado no momento. Tente mais tarde.",
                _ => "A IA não conseguiu processar o pedido agora. Tente de novo."
            };
            throw new InvalidOperationException(msg);
        }

        using var doc = JsonDocument.Parse(json);
        var raiz = doc.RootElement;

        if (raiz.TryGetProperty("usage", out var uso))
            _logger.LogInformation("OpenAI {Modelo}: {Uso}", corpo["model"], uso.ToString());

        // Junta todos os blocos output_text das mensagens de saída
        var sb = new StringBuilder();
        if (raiz.TryGetProperty("output", out var saida) && saida.ValueKind == JsonValueKind.Array)
        {
            foreach (var bloco in saida.EnumerateArray())
            {
                if (!bloco.TryGetProperty("type", out var tipo) || tipo.GetString() != "message") continue;
                if (!bloco.TryGetProperty("content", out var partes)) continue;

                foreach (var parte in partes.EnumerateArray())
                {
                    var tipoParte = parte.TryGetProperty("type", out var tp) ? tp.GetString() : null;
                    if (tipoParte == "refusal")
                        throw new InvalidOperationException("A IA recusou processar este conteúdo.");
                    if (tipoParte == "output_text" && parte.TryGetProperty("text", out var txt))
                        sb.Append(txt.GetString());
                }
            }
        }

        if (sb.Length == 0)
        {
            _logger.LogWarning("Resposta da OpenAI sem texto: {Corpo}", json);
            throw new InvalidOperationException("A IA não devolveu resposta. Tente de novo.");
        }

        return sb.ToString();
    }
}
