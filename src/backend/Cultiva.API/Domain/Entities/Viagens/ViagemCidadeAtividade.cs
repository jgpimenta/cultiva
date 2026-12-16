namespace Cultiva.API.Domain.Entities.Viagens;

/// <summary>O que vou fazer na cidade (passeio, museu, restaurante...), na ordem escolhida.</summary>
public class ViagemCidadeAtividade : BaseEntity
{
    public Guid ViagemCidadeId { get; set; }
    public ViagemCidade Cidade { get; set; } = null!;

    public string Nome { get; set; } = string.Empty;
    public DateOnly? Data { get; set; }
    public TimeOnly? Horario { get; set; }
    public string? Endereco { get; set; }
    public int Ordem { get; set; }
}
