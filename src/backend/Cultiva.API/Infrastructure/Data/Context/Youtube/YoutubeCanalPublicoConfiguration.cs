using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Entities.Youtube;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class YoutubeCanalPublicoConfiguration : IEntityTypeConfiguration<YoutubeCanalPublico>
{
    public void Configure(EntityTypeBuilder<YoutubeCanalPublico> builder)
    {
        builder.ToTable("YoutubeCanalPublico");
        builder.HasQueryFilter(c => c.Ativo);

        builder.Property(c => c.CanalId).HasMaxLength(50).IsRequired();
        builder.Property(c => c.Titulo).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Handle).HasMaxLength(100);
        builder.Property(c => c.Thumbnail).HasMaxLength(500);

        builder.HasIndex(c => new { c.UsuarioId, c.CanalId });

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(c => c.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class YoutubeCanalPublicoColetaConfiguration : IEntityTypeConfiguration<YoutubeCanalPublicoColeta>
{
    public void Configure(EntityTypeBuilder<YoutubeCanalPublicoColeta> builder)
    {
        builder.ToTable("YoutubeCanalPublicoColeta");
        builder.HasQueryFilter(c => c.Ativo);

        builder.Property(c => c.Observacao).HasMaxLength(2000);
        builder.HasIndex(c => new { c.YoutubeCanalPublicoId, c.DtColeta });

        builder.HasOne(c => c.Canal)
            .WithMany(c => c.Coletas)
            .HasForeignKey(c => c.YoutubeCanalPublicoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class YoutubeCanalPublicoTopVideoConfiguration : IEntityTypeConfiguration<YoutubeCanalPublicoTopVideo>
{
    public void Configure(EntityTypeBuilder<YoutubeCanalPublicoTopVideo> builder)
    {
        builder.ToTable("YoutubeCanalPublicoTopVideo");
        builder.HasQueryFilter(v => v.Ativo);

        builder.Property(v => v.VideoId).HasMaxLength(20);
        builder.Property(v => v.Titulo).HasMaxLength(300).IsRequired();
        builder.Property(v => v.Thumbnail).HasMaxLength(500);

        builder.HasIndex(v => new { v.YoutubeCanalPublicoColetaId, v.Short, v.Posicao });

        builder.HasOne(v => v.Coleta)
            .WithMany(c => c.TopVideos)
            .HasForeignKey(v => v.YoutubeCanalPublicoColetaId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
