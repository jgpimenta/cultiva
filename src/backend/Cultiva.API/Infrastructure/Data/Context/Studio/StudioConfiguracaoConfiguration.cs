using Cultiva.API.Domain.Entities.Studio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StudioConfiguracaoConfiguration : IEntityTypeConfiguration<StudioConfiguracao>
{
    public void Configure(EntityTypeBuilder<StudioConfiguracao> builder)
    {
        builder.ToTable("StudioConfiguracao");
        builder.HasQueryFilter(c => c.Ativo);

        builder.Property(c => c.LimiarSilencio).HasPrecision(4, 2);
        builder.Property(c => c.Respiro).HasPrecision(4, 2);
        builder.Property(c => c.AgenteTokenHash).HasMaxLength(64);
        builder.Property(c => c.AgenteNomeMaquina).HasMaxLength(100);
        builder.Property(c => c.AgenteVersao).HasMaxLength(20);

        builder.HasIndex(c => c.UsuarioId).IsUnique();
        builder.HasIndex(c => c.AgenteTokenHash);

        builder.HasOne(c => c.Usuario)
            .WithMany()
            .HasForeignKey(c => c.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
