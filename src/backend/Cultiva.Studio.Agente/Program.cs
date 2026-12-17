using Cultiva.Studio.Agente.Interface;
using Cultiva.Studio.Agente.Servicos;

namespace Cultiva.Studio.Agente;

internal static class Program
{
    /// <summary>WinForms exige STA: por isso o Main é síncrono (sem async/await aqui).</summary>
    [STAThread]
    private static void Main(string[] args)
    {
        // Uma instância por usuário: a segunda execução só termina (o ícone já está na bandeja)
        using var instancia = new Mutex(initiallyOwned: true, @"Local\CultivaStudioAgente", out var primeira);
        if (!primeira) return;

        Log.Info($"Iniciando agente {ApiCliente.Versao}...");
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Log.Erro("Erro na interface.", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Erro("Erro não tratado.", e.ExceptionObject as Exception);

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory
        });
        builder.Logging.ClearProviders();

        var opcoes = builder.Configuration.GetSection("Agente").Get<OpcoesAgente>() ?? new OpcoesAgente();
        var config = Configuracao.Carregar();
        var api = new ApiCliente();
        if (config.ApiUrl is { } url && Configuracao.LerToken() is { } token)
            api.Configurar(url, token);

        builder.WebHost.UseUrls($"http://localhost:{opcoes.Porta}");
        builder.Services.AddSingleton(opcoes);
        builder.Services.AddSingleton(config);
        builder.Services.AddSingleton(api);
        builder.Services.AddSingleton<Estado>();
        builder.Services.AddSingleton<Indice>();
        builder.Services.AddSingleton<Ffmpeg>();
        builder.Services.AddSingleton<Transcritor>();
        builder.Services.AddHostedService<Trabalhador>();

        var app = builder.Build();
        Log.Info($"Servidor local em http://localhost:{opcoes.Porta}; API {config.ApiUrl ?? "(não configurada)"}.");
        ServidorLocal.Mapear(app, opcoes);

        try
        {
            app.StartAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Log.Erro("Não foi possível iniciar o agente.", ex);
            MessageBox.Show($"Não foi possível iniciar o agente do Cultiva Studio na porta {opcoes.Porta}.\n\n{ex.Message}",
                "Cultiva Studio", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new Bandeja(app.Services.GetRequiredService<Estado>(), config, opcoes, api));

        app.StopAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
    }
}
