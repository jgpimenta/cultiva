using Cultiva.API.Domain.Entities.Studio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StudioEtapaConfiguration : IEntityTypeConfiguration<StudioEtapa>
{
    public void Configure(EntityTypeBuilder<StudioEtapa> builder)
    {
        builder.ToTable("StudioEtapa");
        builder.HasQueryFilter(e => e.Ativo);

        builder.Property(e => e.Nome).HasMaxLength(100).IsRequired();
        builder.HasIndex(e => new { e.ProducaoId, e.Ordem });

        builder.HasOne<StudioEtapaModelo>()
            .WithMany()
            .HasForeignKey(e => e.ModeloId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StudioEtapaModeloConfiguration : IEntityTypeConfiguration<StudioEtapaModelo>
{
    public void Configure(EntityTypeBuilder<StudioEtapaModelo> builder)
    {
        builder.ToTable("StudioEtapaModelo");
        builder.HasQueryFilter(m => m.Ativo);

        builder.Property(m => m.Nome).HasMaxLength(100).IsRequired();
        builder.Property(m => m.Dica).HasMaxLength(500);
        builder.Property(m => m.FerramentaNome).HasMaxLength(60);
        builder.Property(m => m.FerramentaUrl).HasMaxLength(300);
        builder.HasIndex(m => new { m.UsuarioId, m.Ordem });

        builder.HasOne(m => m.Usuario)
            .WithMany()
            .HasForeignKey(m => m.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StudioPromptConfiguration : IEntityTypeConfiguration<StudioPrompt>
{
    public void Configure(EntityTypeBuilder<StudioPrompt> builder)
    {
        builder.ToTable("StudioPrompt");
        builder.HasQueryFilter(p => p.Ativo);

        builder.Property(p => p.Titulo).HasMaxLength(120).IsRequired();
        builder.Property(p => p.Texto).IsRequired();
        builder.HasIndex(p => new { p.UsuarioId, p.ModeloId, p.Ordem });

        builder.HasOne(p => p.Usuario)
            .WithMany()
            .HasForeignKey(p => p.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Modelo)
            .WithMany()
            .HasForeignKey(p => p.ModeloId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
