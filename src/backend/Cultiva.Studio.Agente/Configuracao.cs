using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Cultiva.Studio.Agente;

/// <summary>Opções fixas (appsettings.json ao lado do executável).</summary>
public class OpcoesAgente
{
    public int Porta { get; set; } = 5180;
    public string ApiUrlPadrao { get; set; } = "https://jaimepimenta.com.br/cultiva/api";
    public List<string> OrigensPermitidas { get; set; } = new();
    public string? PastaFfmpeg { get; set; }
    public string? ModeloWhisper { get; set; }
    public string Idioma { get; set; } = "pt";

    public string CaminhoFfmpeg => LocalizarFerramenta("ffmpeg.exe");
    public string CaminhoFfprobe => LocalizarFerramenta("ffprobe.exe");

    public const string NomeModeloPadrao = "ggml-large-v3-turbo-q5_0.bin";

    /// <summary>Modelo configurado; senão "modelos" ao lado do agente; senão %LOCALAPPDATA%\CultivaStudio\modelos.</summary>
    public string CaminhoModelo
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(ModeloWhisper)) return ModeloWhisper;
            var aoLado = Path.Combine(AppContext.BaseDirectory, "modelos", NomeModeloPadrao);
            return File.Exists(aoLado) ? aoLado : Path.Combine(Configuracao.PastaDados, "modelos", NomeModeloPadrao);
        }
    }

    private string LocalizarFerramenta(string nome)
    {
        if (!string.IsNullOrWhiteSpace(PastaFfmpeg))
            return Path.Combine(PastaFfmpeg, nome);

        var aoLado = Path.Combine(AppContext.BaseDirectory, "ferramentas", nome);
        if (File.Exists(aoLado)) return aoLado;

        var local = Path.Combine(Configuracao.PastaDados, "ferramentas", nome);
        if (File.Exists(local)) return local;

        return nome; // PATH
    }
}

/// <summary>
/// O que o usuário define na primeira abertura: endereço da API e token (protegido com DPAPI).
/// Fica em %LOCALAPPDATA%\CultivaStudio.
/// </summary>
public class Configuracao
{
    public static string PastaDados { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CultivaStudio");

    private static string ArquivoConfig => Path.Combine(PastaDados, "config.json");
    private static string ArquivoToken => Path.Combine(PastaDados, "token.bin");

    public string? ApiUrl { get; set; }
    public bool Pausado { get; set; }

    public static Configuracao Carregar()
    {
        try
        {
            if (File.Exists(ArquivoConfig))
                return JsonSerializer.Deserialize<Configuracao>(File.ReadAllText(ArquivoConfig)) ?? new();
        }
        catch (Exception ex) { Log.Erro("Configuração ilegível; usando padrão.", ex); }
        return new();
    }

    public void Salvar()
    {
        Directory.CreateDirectory(PastaDados);
        File.WriteAllText(ArquivoConfig, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static string? LerToken()
    {
        try
        {
            if (!File.Exists(ArquivoToken)) return null;
            var bytes = ProtectedData.Unprotect(File.ReadAllBytes(ArquivoToken), null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch (Exception ex)
        {
            Log.Erro("Não foi possível ler o token salvo.", ex);
            return null;
        }
    }

    public static void SalvarToken(string token)
    {
        Directory.CreateDirectory(PastaDados);
        var protegido = ProtectedData.Protect(Encoding.UTF8.GetBytes(token.Trim()), null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(ArquivoToken, protegido);
    }

    /// <summary>Endereço do Studio no site, a partir do endereço da API.</summary>
    public static string UrlDoSite(string apiUrl)
    {
        var u = apiUrl.TrimEnd('/');
        if (u.Contains("localhost:5193", StringComparison.OrdinalIgnoreCase)) return "https://localhost:4200/studio";
        if (u.EndsWith("/api", StringComparison.OrdinalIgnoreCase)) u = u[..^4];
        return u + "/studio";
    }
}

/// <summary>Log simples em arquivo (%LOCALAPPDATA%\CultivaStudio\logs).</summary>
public static class Log
{
    private static readonly object Trava = new();

    public static string Pasta => Path.Combine(Configuracao.PastaDados, "logs");
    public static string ArquivoHoje => Path.Combine(Pasta, $"agente-{DateTime.Now:yyyyMMdd}.log");

    public static void Info(string mensagem) => Escrever("INF", mensagem);

    public static void Erro(string mensagem, Exception? ex = null) =>
        Escrever("ERR", ex is null ? mensagem : $"{mensagem} {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");

    private static void Escrever(string nivel, string mensagem)
    {
        try
        {
            lock (Trava)
            {
                Directory.CreateDirectory(Pasta);
                File.AppendAllText(ArquivoHoje, $"{DateTime.Now:HH:mm:ss} [{nivel}] {mensagem}{Environment.NewLine}");
            }
        }
        catch { /* log nunca derruba o agente */ }
    }
}
