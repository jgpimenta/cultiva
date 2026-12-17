using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace Cultiva.Launcher;

public class MainForm : Form
{
    // Altere estes caminhos conforme a sua máquina
    private readonly string _backendPath = @"E:\cultiva\src\backend\Cultiva.API";

    private readonly string _frontendPath = @"E:\cultiva\cultiva-web";

    private readonly string _agentePath = @"E:\cultiva\src\backend\Cultiva.Studio.Agente";

    private Process? _dotnetProcess;
    private Process? _angularProcess;

    private readonly TextBox _logTextBox;
    private readonly Label _gitStatusLabel;

    private readonly Button _checkGitButton;
    private readonly Button _pushButton;
    private readonly Button _startDotnetButton;
    private readonly Button _startAngularButton;
    private readonly Button _stopDotnetButton;
    private readonly Button _stopAngularButton;
    private readonly Button _stopAllButton;
    private readonly Button _agenteButton;

    public MainForm()
    {
        Text = "Dev Launcher";
        Width = 900;
        Height = 600;
        StartPosition = FormStartPosition.CenterScreen;

        var mainPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 1,
            RowCount = 4
        };

        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var titleLabel = new Label
        {
            Text = "Dev Launcher",
            AutoSize = true,
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 12)
        };

        mainPanel.Controls.Add(titleLabel, 0, 0);

        var gitPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        _gitStatusLabel = new Label
        {
            Text = "Git: não verificado",
            AutoSize = true,
            Padding = new Padding(8, 8, 8, 8),
            ForeColor = Color.DarkOrange
        };

        _checkGitButton = CreateButton("Verificar Git", CheckGitButton_Click);
        _pushButton = CreateButton("Fazer Push", PushButton_Click);

        gitPanel.Controls.Add(_checkGitButton);
        gitPanel.Controls.Add(_pushButton);
        gitPanel.Controls.Add(_gitStatusLabel);

        mainPanel.Controls.Add(gitPanel, 0, 1);

        var processPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        _startDotnetButton = CreateButton("Iniciar .NET", StartDotnetButton_Click);
        _startAngularButton = CreateButton("Iniciar Angular", StartAngularButton_Click);
        _stopDotnetButton = CreateButton("Parar .NET", StopDotnetButton_Click);
        _stopAngularButton = CreateButton("Parar Angular", StopAngularButton_Click);
        _stopAllButton = CreateButton("Parar Tudo", StopAllButton_Click);
        _agenteButton = CreateButton("Agente do Studio", AgenteButton_Click);

        processPanel.Controls.Add(_startDotnetButton);
        processPanel.Controls.Add(_startAngularButton);
        processPanel.Controls.Add(_stopDotnetButton);
        processPanel.Controls.Add(_stopAngularButton);
        processPanel.Controls.Add(_stopAllButton);
        processPanel.Controls.Add(_agenteButton);

        mainPanel.Controls.Add(processPanel, 0, 2);

        _logTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            Font = new Font("Consolas", 10),
            BackColor = Color.Black,
            ForeColor = Color.LightGreen
        };

        mainPanel.Controls.Add(_logTextBox, 0, 3);

        Controls.Add(mainPanel);

        FormClosing += MainForm_FormClosing;

        Log("Aplicação iniciada.");
        Log($"Backend: {_backendPath}");
        Log($"Frontend: {_frontendPath}");
    }

    private Button CreateButton(string text, EventHandler clickHandler)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 36,
            Margin = new Padding(4)
        };

        button.Click += clickHandler;
        return button;
    }

    private async void CheckGitButton_Click(object? sender, EventArgs e)
    {
        await CheckGitAsync();
    }

    private async void PushButton_Click(object? sender, EventArgs e)
    {
        await PushGitAsync();
    }

    private void StartDotnetButton_Click(object? sender, EventArgs e)
    {
        StartDotnet();
    }

    private void StartAngularButton_Click(object? sender, EventArgs e)
    {
        StartAngular();
    }

    private async void StopDotnetButton_Click(object? sender, EventArgs e)
    {
        _dotnetProcess = await StopProcessAsync(_dotnetProcess,".NET");
    }

    private async void StopAngularButton_Click(object? sender, EventArgs e)
    {
        _angularProcess = await StopProcessAsync(_angularProcess, "Angular");
    }

    private async void StopAllButton_Click(object? sender, EventArgs e)
    {
        _dotnetProcess = await StopProcessAsync(_dotnetProcess, ".NET");
        _angularProcess = await StopProcessAsync(_angularProcess, "Angular");
    }

    private async Task CheckGitAsync()
    {
        try
        {
            ValidateDirectory(_backendPath);

            SetGitStatus("Git: verificando...", Color.DarkOrange);
            Log("");
            Log("=== Verificando Git ===");

            var fetchResult = await RunCommandAsync(
                "git",
                new[] { "fetch", "--prune" },
                _backendPath);

            if (fetchResult.ExitCode != 0)
            {
                SetGitStatus("Git: erro no fetch", Color.Red);
                Log(fetchResult.Output);
                return;
            }

            var statusResult = await RunCommandAsync(
                "git",
                new[] { "status", "-sb" },
                _backendPath);

            if (statusResult.ExitCode != 0)
            {
                SetGitStatus("Git: erro", Color.Red);
                Log(statusResult.Output);
                return;
            }

            var statusLine = statusResult.Output
                .Split(Environment.NewLine)
                .FirstOrDefault(line => line.StartsWith("##"));

            if (string.IsNullOrWhiteSpace(statusLine))
            {
                SetGitStatus("Git: status desconhecido", Color.DarkOrange);
                Log(statusResult.Output);
                return;
            }

            Log(statusLine);

            var ahead = ExtractGitNumber(statusLine, "ahead");
            var behind = ExtractGitNumber(statusLine, "behind");

            if (behind > 0)
            {
                SetGitStatus(
                    $"Git: {behind} commit(s) atrás",
                    Color.Red);

                Log("O repositório local precisa ser atualizado antes do push.");
            }
            else if (ahead > 0)
            {
                SetGitStatus(
                    $"Git: {ahead} commit(s) para enviar",
                    Color.DarkGreen);

                Log("Existem commits locais aguardando push.");
            }
            else
            {
                SetGitStatus(
                    "Git: sincronizado",
                    Color.DarkGreen);

                Log("O repositório local está sincronizado com o remoto.");
            }

            if (statusResult.Output.Contains(" M ") ||
                statusResult.Output.Contains("??"))
            {
                Log("Atenção: existem alterações locais não commitadas.");
            }
        }
        catch (Exception ex)
        {
            SetGitStatus("Git: erro", Color.Red);
            Log($"Erro: {ex.Message}");
        }
    }

    private async Task PushGitAsync()
    {
        try
        {
            ValidateDirectory(_backendPath);

            Log("");
            Log("=== Commit e Push Automático ===");

            Log("Atualizando informações do repositório remoto...");

            var fetchResult = await RunCommandAsync(
                "git",
                new[] { "fetch", "--prune" },
                _backendPath);

            if (fetchResult.ExitCode != 0)
            {
                Log("Erro ao executar git fetch.");
                Log(fetchResult.Output);
                SetGitStatus("Git: erro no fetch", Color.Red);
                return;
            }

            var branchStatusResult = await RunCommandAsync(
                "git",
                new[] { "status", "-sb" },
                _backendPath);

            if (branchStatusResult.ExitCode != 0)
            {
                Log("Não foi possível verificar o status do Git.");
                Log(branchStatusResult.Output);
                SetGitStatus("Git: erro", Color.Red);
                return;
            }

            var branchStatusLine = branchStatusResult.Output
                .Split(
                    new[] { Environment.NewLine },
                    StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(line => line.StartsWith("##"));

            if (!string.IsNullOrWhiteSpace(branchStatusLine))
            {
                var behind = ExtractGitNumber(branchStatusLine, "behind");

                if (behind > 0)
                {
                    Log("Push cancelado.");
                    Log(
                        $"O repositório local está {behind} commit(s) atrás do remoto.");
                    Log("Faça um pull ou rebase antes de enviar suas alterações.");

                    SetGitStatus(
                        $"Git: {behind} commit(s) atrás",
                        Color.Red);

                    return;
                }
            }

            var changesResult = await RunCommandAsync(
                "git",
                new[] { "status", "--porcelain" },
                _backendPath);

            if (changesResult.ExitCode != 0)
            {
                Log("Não foi possível verificar as alterações locais.");
                Log(changesResult.Output);
                SetGitStatus("Git: erro", Color.Red);
                return;
            }

            if (!string.IsNullOrWhiteSpace(changesResult.Output))
            {
                Log("Alterações locais encontradas.");
                Log("Executando git add . ...");

                var addResult = await RunCommandAsync(
                    "git",
                    new[] { "add", "." },
                    _backendPath);

                if (addResult.ExitCode != 0)
                {
                    Log("Erro ao adicionar arquivos ao stage.");
                    Log(addResult.Output);
                    SetGitStatus("Git: erro no add", Color.Red);
                    return;
                }

                var commitMessage =
                    $"Atualização automática - {DateTime.Now:yyyy-MM-dd HH:mm:ss}";

                Log($"Criando commit: {commitMessage}");

                var commitResult = await RunCommandAsync(
                    "git",
                    new[] { "commit", "-m", commitMessage },
                    _backendPath);

                Log(commitResult.Output);

                if (commitResult.ExitCode != 0)
                {
                    Log("Não foi possível criar o commit.");
                    SetGitStatus("Git: erro no commit", Color.Red);
                    return;
                }

                Log("Commit criado com sucesso.");
            }
            else
            {
                Log("Nenhuma alteração local para criar commit.");
            }

            Log("Executando git push ...");

            var pushResult = await RunCommandAsync(
                "git",
                new[] { "push" },
                _backendPath);

            Log(pushResult.Output);

            if (pushResult.ExitCode == 0)
            {
                SetGitStatus("Git: sincronizado", Color.DarkGreen);
                Log("Push concluído com sucesso.");
            }
            else
            {
                SetGitStatus("Git: erro no push", Color.Red);
                Log("O push falhou.");
            }
        }
        catch (Exception ex)
        {
            SetGitStatus("Git: erro", Color.Red);
            Log($"Erro durante commit e push: {ex.Message}");
        }
    }

    /// <summary>
    /// Reserva: no uso normal o agente inicia com o Windows. Abre o agente instalado; sem instalação,
    /// roda o projeto (dotnet run). Ele é instância única: se já estiver aberto, nada acontece.
    /// </summary>
    private void AgenteButton_Click(object? sender, EventArgs e)
    {
        try
        {
            var instalado = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CultivaStudio", "app", "CultivaStudioAgente.exe");

            if (File.Exists(instalado))
            {
                Process.Start(new ProcessStartInfo(instalado) { UseShellExecute = true });
                Log($"Agente do Studio aberto: {instalado}");
                return;
            }

            ValidateDirectory(_agentePath);
            Process.Start(new ProcessStartInfo("dotnet", "run -c Release")
            {
                WorkingDirectory = _agentePath,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            Log("Agente do Studio iniciado pelo projeto (dotnet run). O ícone aparece perto do relógio.");
        }
        catch (Exception ex)
        {
            Log($"Erro ao iniciar o agente do Studio: {ex.Message}");
        }
    }

    private void StartDotnet()
    {
        try
        {
            ValidateDirectory(_backendPath);

            if (_dotnetProcess is { HasExited: false })
            {
                Log(".NET já está em execução.");
                return;
            }

            Log("");
            Log("=== Iniciando .NET ===");

            _dotnetProcess = StartLongRunningProcess(
                "dotnet",
                new[] { "run" },
                _backendPath,
                ".NET");

            Log($".NET iniciado. PID: {_dotnetProcess.Id}");
        }
        catch (Exception ex)
        {
            Log($"Erro ao iniciar .NET: {ex.Message}");
        }
    }

    private void StartAngular()
    {
        try
        {
            ValidateDirectory(_frontendPath);

            if (_angularProcess is { HasExited: false })
            {
                Log("Angular já está em execução.");
                return;
            }

            Log("");
            Log("=== Iniciando Angular ===");

            _angularProcess = StartLongRunningProcess(
                "cmd.exe",
                new[] { "/c", "ng serve" },
                _frontendPath,
                "Angular");

            Log($"Angular iniciado. PID: {_angularProcess.Id}");
        }
        catch (Exception ex)
        {
            Log($"Erro ao iniciar Angular: {ex.Message}");
        }
    }

    private Process StartLongRunningProcess(
        string fileName,
        IEnumerable<string> arguments,
        string workingDirectory,
        string processName)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        var process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };

        process.OutputDataReceived += (_, args) =>
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                Log($"[{processName}] {args.Data}");
            }
        };

        process.ErrorDataReceived += (_, args) =>
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                Log($"[{processName}] {args.Data}");
            }
        };

        process.Exited += (_, _) =>
        {
            Log($"[{processName}] processo encerrado.");
        };

        if (!process.Start())
        {
            throw new InvalidOperationException(
                $"Não foi possível iniciar o processo {processName}.");
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        return process;
    }

    private async Task<Process?> StopProcessAsync(
        Process? process,
        string processName)
    {
        if (process is null)
        {
            Log($"{processName} não está em execução.");
            return null;
        }

        try
        {
            if (process.HasExited)
            {
                process.Dispose();

                Log($"{processName} já estava encerrado.");

                return null;
            }

            Log($"Encerrando {processName}...");

            var killResult = await RunCommandAsync(
                "taskkill",
                new[]
                {
                "/PID",
                process.Id.ToString(),
                "/T",
                "/F"
                },
                Environment.CurrentDirectory);

            Log(killResult.Output);

            process.Dispose();

            Log($"{processName} encerrado.");
        }
        catch (Exception ex)
        {
            Log($"Erro ao encerrar {processName}: {ex.Message}");
        }

        return null;
    }

    private async Task<CommandResult> RunCommandAsync(
        string fileName,
        IEnumerable<string> arguments,
        string workingDirectory)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process
        {
            StartInfo = startInfo
        };

        var output = new StringBuilder();

        process.OutputDataReceived += (_, args) =>
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                output.AppendLine(args.Data);
            }
        };

        process.ErrorDataReceived += (_, args) =>
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                output.AppendLine(args.Data);
            }
        };

        if (!process.Start())
        {
            throw new InvalidOperationException(
                $"Não foi possível iniciar o comando: {fileName}");
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync();

        return new CommandResult(
            process.ExitCode,
            output.ToString());
    }

    private static int ExtractGitNumber(string text, string keyword)
    {
        var match = Regex.Match(
            text,
            $@"{keyword}\s+(\d+)",
            RegexOptions.IgnoreCase);

        return match.Success
            ? int.Parse(match.Groups[1].Value)
            : 0;
    }

    private static void ValidateDirectory(string path)
    {
        if (!Directory.Exists(path))
        {
            throw new DirectoryNotFoundException(
                $"Diretório não encontrado: {path}");
        }
    }

    private void SetGitStatus(string text, Color color)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => SetGitStatus(text, color));
            return;
        }

        _gitStatusLabel.Text = text;
        _gitStatusLabel.ForeColor = color;
    }

    private void Log(string message)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => Log(message));
            return;
        }

        _logTextBox.AppendText(
            $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }

    private async void MainForm_FormClosing(
        object? sender,
        FormClosingEventArgs e)
    {
        _dotnetProcess = await StopProcessAsync(_dotnetProcess, ".NET");
        _angularProcess = await StopProcessAsync(_angularProcess, "Angular");
    }

    private sealed record CommandResult(
        int ExitCode,
        string Output);
}