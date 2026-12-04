namespace Cultiva.API.Application.DTOs.Viagens;

public class MoedaDTO
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public string Simbolo { get; set; } = string.Empty;
}

public class CatalogoDTO
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
}
