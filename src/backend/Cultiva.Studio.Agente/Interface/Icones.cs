using System.Drawing.Drawing2D;

namespace Cultiva.Studio.Agente.Interface;

/// <summary>Ícones desenhados em tempo de execução (sem arquivos .ico): verde conectado, laranja trabalhando, cinza desligado.</summary>
public static class Icones
{
    public static Icon Principal { get; } = Desenhar(Color.FromArgb(30, 92, 56));
    public static Icon Conectado { get; } = Desenhar(Color.FromArgb(22, 163, 74));
    public static Icon Trabalhando { get; } = Desenhar(Color.FromArgb(245, 158, 11));
    public static Icon Desligado { get; } = Desenhar(Color.FromArgb(156, 163, 175));

    private static Icon Desenhar(Color cor)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var fundo = new SolidBrush(cor);
            g.FillEllipse(fundo, 1, 1, 30, 30);
            // "play" branco
            using var branco = new SolidBrush(Color.White);
            g.FillPolygon(branco, [new Point(12, 9), new Point(24, 16), new Point(12, 23)]);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}
