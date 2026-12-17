using Cultiva.API.Domain.Entities.Studio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StudioTarefaConfiguration : IEntityTypeConfiguration<StudioTarefa>
{
    public void Configure(EntityTypeBuilder<StudioTarefa> builder)
    {
        builder.ToTable("StudioTarefa");
        builder.HasQueryFilter(t => t.Ativo);

        builder.HasIndex(t => new { t.UsuarioId, t.Status, t.DtCriacao });
        builder.HasIndex(t => t.ReferenciaId);
    }
}
