using Cultiva.API.Domain.Entities;

namespace Cultiva.API.Domain.Entities;

// Esse entitie representa um projeto do Salic, que é uma base de dados de projetos culturais no Brasil.
// Ele herda de BaseEntity, que provavelmente contém propriedades comuns como Id, CreatedAt, UpdatedAt, etc.
// Ela é usada para importação via PYTHON
public class SalicProjeto : BaseEntity
{
    public string? Nome { get; set; }
    public string? PRONAC { get; set; }
    public string? Proponente { get; set; }
    public string? Municipio { get; set; }
    public string? Situacao { get; set; }
    public string? IngestedAt { get; set; }
}