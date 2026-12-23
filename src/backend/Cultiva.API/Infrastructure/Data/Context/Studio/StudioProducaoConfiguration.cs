using Cultiva.API.Domain.Entities.Studio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StudioProducaoConfiguration : IEntityTypeConfiguration<StudioProducao>
{
    public void Configure(EntityTypeBuilder<StudioProducao> builder)
    {
        builder.ToTable("StudioProducao");
        builder.HasQueryFilter(p => p.Ativo);

        builder.Property(p => p.Titulo).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Local).HasMaxLength(200);
        builder.Property(p => p.UrlYoutube).HasMaxLength(300);
        builder.Property(p => p.YtTitulo).HasMaxLength(200);
        builder.Property(p => p.YtTags).HasMaxLength(1000);
        builder.Property(p => p.YtHashtags).HasMaxLength(500);

        builder.HasIndex(p => new { p.UsuarioId, p.Arquivada });

        builder.HasOne(p => p.Usuario)
            .WithMany()
            .HasForeignKey(p => p.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Etapas)
            .WithOne(e => e.Producao)
            .HasForeignKey(e => e.ProducaoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.Transcricao)
            .WithOne(t => t.Producao)
            .HasForeignKey<StudioTranscricao>(t => t.ProducaoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class StudioTranscricaoConfiguration : IEntityTypeConfiguration<StudioTranscricao>
{
    public void Configure(EntityTypeBuilder<StudioTranscricao> builder)
    {
        builder.ToTable("StudioTranscricao");
        builder.HasQueryFilter(t => t.Ativo);

        builder.Property(t => t.Caminho).HasMaxLength(500).IsRequired();
        builder.Property(t => t.Arquivo).HasMaxLength(500);
        builder.Property(t => t.DuracaoSeg).HasPrecision(10, 3);
    }
}
