using Cultiva.API.Domain.Entities.Studio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StudioClipeConfiguration : IEntityTypeConfiguration<StudioClipe>
{
    public void Configure(EntityTypeBuilder<StudioClipe> builder)
    {
        builder.ToTable("StudioClipe");
        builder.HasQueryFilter(c => c.Ativo);

        builder.Property(c => c.NomeArquivo).HasMaxLength(260).IsRequired();
        builder.Property(c => c.CaminhoRelativo).HasMaxLength(500).IsRequired();
        builder.Property(c => c.DuracaoSeg).HasPrecision(10, 3);
        builder.Property(c => c.Fps).HasPrecision(7, 3);
        builder.Property(c => c.ProporcaoFala).HasPrecision(5, 2);
        builder.Property(c => c.Observacao).HasMaxLength(500);

        builder.HasIndex(c => new { c.GravacaoId, c.Ordem });

        builder.HasMany(c => c.Trechos)
            .WithOne(t => t.Clipe)
            .HasForeignKey(t => t.ClipeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
