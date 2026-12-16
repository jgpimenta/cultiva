using Cultiva.API.Domain.Entities.Youtube;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class YoutubeContaConfiguration : IEntityTypeConfiguration<YoutubeConta>
{
    public void Configure(EntityTypeBuilder<YoutubeConta> builder)
    {
        builder.ToTable("YoutubeConta");
        builder.HasQueryFilter(c => c.Ativo);

        builder.Property(c => c.CanalId).HasMaxLength(50).IsRequired();
        builder.Property(c => c.CanalTitulo).HasMaxLength(200).IsRequired();
        builder.Property(c => c.CanalHandle).HasMaxLength(100);
        builder.Property(c => c.CanalThumbnail).HasMaxLength(500);
        builder.Property(c => c.RefreshTokenProtegido).HasMaxLength(2000).IsRequired();
        builder.Property(c => c.ReportingJobId).HasMaxLength(100);

        // Uma conta por projeto
        builder.HasIndex(c => c.ProjetoId).IsUnique();

        builder.HasOne(c => c.Projeto)
            .WithMany()
            .HasForeignKey(c => c.ProjetoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class YoutubeSincronizacaoConfiguration : IEntityTypeConfiguration<YoutubeSincronizacao>
{
    public void Configure(EntityTypeBuilder<YoutubeSincronizacao> builder)
    {
        builder.ToTable("YoutubeSincronizacao");
        builder.HasQueryFilter(s => s.Ativo);

        builder.Property(s => s.Avisos).HasMaxLength(4000);
        builder.HasIndex(s => new { s.ProjetoId, s.DtCriacao });

        builder.HasOne(s => s.Projeto)
            .WithMany()
            .HasForeignKey(s => s.ProjetoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class YoutubeVideoConfiguration : IEntityTypeConfiguration<YoutubeVideo>
{
    public void Configure(EntityTypeBuilder<YoutubeVideo> builder)
    {
        builder.ToTable("YoutubeVideo");
        builder.HasQueryFilter(v => v.Ativo);

        builder.Property(v => v.VideoId).HasMaxLength(20).IsRequired();
        builder.Property(v => v.CanalId).HasMaxLength(50).IsRequired();
        builder.Property(v => v.Titulo).HasMaxLength(300).IsRequired();
        builder.Property(v => v.Link).HasMaxLength(200).IsRequired();
        builder.Property(v => v.Thumbnail).HasMaxLength(500);

        // Mesmo vídeo não se repete no projeto: se já existe, só atualiza
        builder.HasIndex(v => new { v.ProjetoId, v.VideoId }).IsUnique();

        builder.HasOne(v => v.Projeto)
            .WithMany()
            .HasForeignKey(v => v.ProjetoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class YoutubeVideoMetricaConfiguration : IEntityTypeConfiguration<YoutubeVideoMetrica>
{
    public void Configure(EntityTypeBuilder<YoutubeVideoMetrica> builder)
    {
        builder.ToTable("YoutubeVideoMetrica");
        builder.HasQueryFilter(m => m.Ativo);

        builder.Property(m => m.OrigensTrafego).HasMaxLength(1000);
        builder.Property(m => m.Dispositivos).HasMaxLength(1000);

        builder.HasIndex(m => new { m.YoutubeVideoId, m.DtColeta });

        builder.HasOne(m => m.Video)
            .WithMany(v => v.Metricas)
            .HasForeignKey(m => m.YoutubeVideoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Sincronizacao)
            .WithMany(s => s.Metricas)
            .HasForeignKey(m => m.YoutubeSincronizacaoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class YoutubeImpressaoDiariaConfiguration : IEntityTypeConfiguration<YoutubeImpressaoDiaria>
{
    public void Configure(EntityTypeBuilder<YoutubeImpressaoDiaria> builder)
    {
        builder.ToTable("YoutubeImpressaoDiaria");

        builder.Property(i => i.VideoId).HasMaxLength(20).IsRequired();

        // Um registro por vídeo e dia no projeto
        builder.HasIndex(i => new { i.ProjetoId, i.VideoId, i.Data }).IsUnique();
        builder.HasIndex(i => new { i.ProjetoId, i.Data });

        builder.HasOne<Cultiva.API.Domain.Entities.Projeto>()
            .WithMany()
            .HasForeignKey(i => i.ProjetoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
