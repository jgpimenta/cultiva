using Cultiva.API.Domain.Entities.Studio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StudioVideoConfiguration : IEntityTypeConfiguration<StudioVideo>
{
    public void Configure(EntityTypeBuilder<StudioVideo> builder)
    {
        builder.ToTable("StudioVideo");

        builder.HasQueryFilter(v => v.Ativo);

        builder.Property(v => v.Titulo).HasMaxLength(200).IsRequired();
        builder.Property(v => v.Tipo).IsRequired();
        builder.Property(v => v.Status).IsRequired();
        builder.Property(v => v.Proporcao).IsRequired();
        builder.Property(v => v.RoteiroInstrucoes).HasMaxLength(2000);

        builder.HasOne(v => v.VideoOrigem)
            .WithMany(v => v.Shorts)
            .HasForeignKey(v => v.VideoOrigemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
