using Cultiva.API.Domain.Entities.Studio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StudioIdeiaConfiguration : IEntityTypeConfiguration<StudioIdeia>
{
    public void Configure(EntityTypeBuilder<StudioIdeia> builder)
    {
        builder.ToTable("StudioIdeia");

        builder.HasQueryFilter(i => i.Ativo);

        builder.Property(i => i.Titulo).HasMaxLength(200).IsRequired();
        builder.Property(i => i.Local).HasMaxLength(200);
        builder.Property(i => i.Tags).HasMaxLength(500);
        builder.Property(i => i.Formato).IsRequired();
        builder.Property(i => i.Status).IsRequired();
        builder.Property(i => i.Prioridade).IsRequired();

        builder.HasIndex(i => new { i.UsuarioId, i.Status });

        builder.HasOne(i => i.Usuario)
            .WithMany()
            .HasForeignKey(i => i.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(i => i.Videos)
            .WithOne(v => v.Ideia)
            .HasForeignKey(v => v.IdeiaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
