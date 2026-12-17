using Cultiva.Studio.Agente.Servicos;

namespace Cultiva.Studio.Agente.Interface;

/// <summary>Primeira configuração: endereço do Cultiva e token do agente.</summary>
public class FormConfiguracao : Form
{
    private readonly ComboBox _api = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
    private readonly TextBox _token = new() { Dock = DockStyle.Fill, UseSystemPasswordChar = true, PlaceholderText = "cvs_..." };
    private readonly CheckBox _iniciar = new() { Text = "Iniciar com o Windows", Checked = true, AutoSize = true };
    private readonly Label _status = new() { AutoSize = true, ForeColor = Color.DimGray, MaximumSize = new Size(440, 0) };
    private readonly Button _salvar = new() { Text = "Testar e salvar", AutoSize = true };

    public string ApiUrl => _api.Text.Trim();
    public string Token => _token.Text.Trim();
    public bool IniciarComWindows => _iniciar.Checked;

    public FormConfiguracao(string apiUrlAtual, string apiUrlPadrao)
    {
        Text = "Cultiva Studio: configurar agente";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(16);
        Font = new Font("Segoe UI", 9.5f);
        Icon = Icones.Principal;

        _api.Items.AddRange([apiUrlPadrao, "http://localhost:5193"]);
        _api.Text = string.IsNullOrWhiteSpace(apiUrlAtual) ? apiUrlPadrao : apiUrlAtual;
        _iniciar.Checked = InicioAutomatico.Ativo || string.IsNullOrWhiteSpace(apiUrlAtual);

        var grade = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Width = 460, Dock = DockStyle.Fill };
        grade.Controls.Add(new Label
        {
            Text = "No site, abra Studio > Configuração, clique em \"Gerar token\" e cole aqui.",
            AutoSize = true,
            MaximumSize = new Size(440, 0)
        });
        grade.Controls.Add(Rotulo("Endereço da API do Cultiva"));
        grade.Controls.Add(_api);
        grade.Controls.Add(Rotulo("Token do agente"));
        grade.Controls.Add(_token);
        grade.Controls.Add(_iniciar);
        grade.Controls.Add(_status);

        var botoes = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
        var cancelar = new Button { Text = "Cancelar", AutoSize = true, DialogResult = DialogResult.Cancel };
        botoes.Controls.Add(_salvar);
        botoes.Controls.Add(cancelar);
        grade.Controls.Add(botoes);
        Controls.Add(grade);

        AcceptButton = _salvar;
        CancelButton = cancelar;
        _salvar.Click += async (_, _) => await TestarAsync();
    }

    private static Label Rotulo(string texto) => new() { Text = texto, AutoSize = true, Margin = new Padding(0, 10, 0, 2), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };

    private async Task TestarAsync()
    {
        if (!Uri.TryCreate(ApiUrl, UriKind.Absolute, out _)) { _status.Text = "Endereço inválido."; return; }
        if (Token.Length < 10) { _status.Text = "Cole o token gerado no site."; return; }

        _salvar.Enabled = false;
        _status.ForeColor = Color.DimGray;
        _status.Text = "Testando...";
        try
        {
            var api = new ApiCliente();
            api.Configurar(ApiUrl, Token);
            await api.SinalAsync(partida: false, CancellationToken.None);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            _status.ForeColor = Color.Firebrick;
            _status.Text = ex is AcessoNegadoException ? "Token recusado. Gere um novo no site e cole aqui." : $"Não conectou: {ex.Message}";
            _salvar.Enabled = true;
        }
    }
}
