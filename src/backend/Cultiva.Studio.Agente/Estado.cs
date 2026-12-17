namespace Cultiva.Studio.Agente;

/// <summary>Estado compartilhado entre o trabalhador, o servidor local e o ícone da bandeja.</summary>
public class Estado
{
    public event Action? Mudou;

    public bool Conectado { get; private set; }
    public bool Ocupado { get; private set; }
    public string Texto { get; private set; } = "Iniciando...";
    public string? UltimoErro { get; private set; }

    public void Definir(bool conectado, bool ocupado, string texto, string? erro = null)
    {
        Conectado = conectado;
        Ocupado = ocupado;
        Texto = texto;
        UltimoErro = erro;
        Mudou?.Invoke();
    }

    public void AtualizarTexto(string texto)
    {
        Texto = texto;
        Mudou?.Invoke();
    }

    /// <summary>Pedido de notificação do Windows (balão).</summary>
    public event Action<string, string>? Notificar;

    public void Avisar(string titulo, string mensagem) => Notificar?.Invoke(titulo, mensagem);
}
