using Cultiva.API.Domain.Entities.Studio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StudioTrechoConfiguration : IEntityTypeConfiguration<StudioTrecho>
{
    public void Configure(EntityTypeBuilder<StudioTrecho> builder)
    {
        builder.ToTable("StudioTrecho");
        builder.HasQueryFilter(t => t.Ativo);

        builder.Property(t => t.Inicio).HasPrecision(10, 3);
        builder.Property(t => t.Fim).HasPrecision(10, 3);
        builder.Property(t => t.Texto).HasMaxLength(2000).IsRequired();

        builder.HasIndex(t => new { t.ClipeId, t.Ordem });
    }
}
