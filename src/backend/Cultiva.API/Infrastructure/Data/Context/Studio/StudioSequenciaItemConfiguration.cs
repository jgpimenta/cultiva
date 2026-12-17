using Cultiva.API.Domain.Entities.Studio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StudioSequenciaItemConfiguration : IEntityTypeConfiguration<StudioSequenciaItem>
{
    public void Configure(EntityTypeBuilder<StudioSequenciaItem> builder)
    {
        builder.ToTable("StudioSequenciaItem");
        builder.HasQueryFilter(s => s.Ativo);

        builder.Property(s => s.Inicio).HasPrecision(10, 3);
        builder.Property(s => s.Fim).HasPrecision(10, 3);
        builder.Property(s => s.EnquadramentoX).HasPrecision(4, 3);
        builder.Property(s => s.Rotulo).HasMaxLength(60);

        builder.HasIndex(s => new { s.VideoId, s.Ordem });

        builder.HasOne(s => s.Video)
            .WithMany(v => v.Sequencia)
            .HasForeignKey(s => s.VideoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Clipe)
            .WithMany()
            .HasForeignKey(s => s.ClipeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
