namespace Cultiva.API.Domain.Entities.Viagens;

public class ViagemCategoria
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public int Ordem { get; set; }
    public bool Ativo { get; set; } = true;
}
