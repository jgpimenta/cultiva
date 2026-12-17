using System.Diagnostics;
using Cultiva.Studio.Agente.Servicos;

namespace Cultiva.Studio.Agente.Interface;

/// <summary>Ícone perto do relógio, com menu e notificações.</summary>
public class Bandeja : ApplicationContext
{
    private readonly NotifyIcon _icone;
    private readonly ToolStripMenuItem _status = new("Iniciando...") { Enabled = false };
    private readonly ToolStripMenuItem _pausar = new("Pausar tarefas");
    private readonly ToolStripMenuItem _inicio = new("Iniciar com o Windows");
    private readonly Estado _estado;
    private readonly Configuracao _config;
    private readonly OpcoesAgente _opcoes;
    private readonly ApiCliente _api;
    private readonly SynchronizationContext _ui;

    public Bandeja(Estado estado, Configuracao config, OpcoesAgente opcoes, ApiCliente api)
    {
        _estado = estado;
        _config = config;
        _opcoes = opcoes;
        _api = api;
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

        var menu = new ContextMenuStrip();
        menu.Items.Add(_status);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Abrir Cultiva Studio", null, (_, _) => AbrirSite());
        menu.Items.Add(_pausar);
        menu.Items.Add(_inicio);
        menu.Items.Add("Configurar token...", null, (_, _) => Configurar());
        menu.Items.Add("Ver log", null, (_, _) => AbrirLog());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Sair", null, (_, _) => Sair());

        _pausar.Checked = config.Pausado;
        _pausar.Click += (_, _) =>
        {
            _config.Pausado = !_config.Pausado;
            _config.Salvar();
            _pausar.Checked = _config.Pausado;
        };
        _inicio.Checked = InicioAutomatico.Ativo;
        _inicio.Click += (_, _) =>
        {
            InicioAutomatico.Definir(!InicioAutomatico.Ativo);
            _inicio.Checked = InicioAutomatico.Ativo;
        };

        _icone = new NotifyIcon
        {
            Icon = Icones.Desligado,
            Text = "Cultiva Studio",
            ContextMenuStrip = menu,
            Visible = true
        };
        _icone.DoubleClick += (_, _) => AbrirSite();

        _estado.Mudou += () => _ui.Post(_ => Atualizar(), null);
        _estado.Notificar += (titulo, msg) => _ui.Post(_ => _icone.ShowBalloonTip(5000, titulo, msg, ToolTipIcon.Info), null);
        Atualizar();

        if (!_api.Configurado)
            _ui.Post(_ => Configurar(), null);
    }

    private void Atualizar()
    {
        _status.Text = _estado.Texto;
        _icone.Icon = !_estado.Conectado ? Icones.Desligado : _estado.Ocupado ? Icones.Trabalhando : Icones.Conectado;
        var dica = $"Cultiva Studio: {_estado.Texto}";
        _icone.Text = dica.Length > 63 ? dica[..60] + "..." : dica; // limite do Windows
    }

    private void Configurar()
    {
        using var form = new FormConfiguracao(_config.ApiUrl ?? "", _opcoes.ApiUrlPadrao);
        if (form.ShowDialog() != DialogResult.OK) return;

        _config.ApiUrl = form.ApiUrl;
        _config.Salvar();
        Configuracao.SalvarToken(form.Token);
        InicioAutomatico.Definir(form.IniciarComWindows);
        _inicio.Checked = InicioAutomatico.Ativo;
        _api.Configurar(form.ApiUrl, form.Token);
        Log.Info($"Agente configurado para {form.ApiUrl}.");
        _icone.ShowBalloonTip(4000, "Cultiva Studio", "Agente conectado ao Cultiva.", ToolTipIcon.Info);
    }

    private void AbrirSite() =>
        Abrir(Configuracao.UrlDoSite(_config.ApiUrl ?? _opcoes.ApiUrlPadrao));

    private static void AbrirLog()
    {
        Directory.CreateDirectory(Log.Pasta);
        Abrir(File.Exists(Log.ArquivoHoje) ? Log.ArquivoHoje : Log.Pasta);
    }

    private static void Abrir(string alvo)
    {
        try { Process.Start(new ProcessStartInfo(alvo) { UseShellExecute = true }); }
        catch (Exception ex) { Log.Erro($"Não foi possível abrir {alvo}", ex); }
    }

    private void Sair()
    {
        _icone.Visible = false;
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _icone.Dispose();
        base.Dispose(disposing);
    }
}
