using Microsoft.Win32;

namespace Cultiva.Studio.Agente.Interface;

/// <summary>Liga/desliga o início junto com o Windows (HKCU\...\Run, só para este usuário).</summary>
public static class InicioAutomatico
{
    private const string Chave = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Nome = "CultivaStudioAgente";

    public static bool Ativo
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Chave);
            return k?.GetValue(Nome) is string;
        }
    }

    public static void Definir(bool ativo)
    {
        using var k = Registry.CurrentUser.CreateSubKey(Chave);
        if (ativo) k.SetValue(Nome, $"\"{Environment.ProcessPath}\"");
        else k.DeleteValue(Nome, throwOnMissingValue: false);
    }
}
