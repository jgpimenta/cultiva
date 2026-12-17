using Cultiva.API.Domain.Entities.Studio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StudioGravacaoConfiguration : IEntityTypeConfiguration<StudioGravacao>
{
    public void Configure(EntityTypeBuilder<StudioGravacao> builder)
    {
        builder.ToTable("StudioGravacao");
        builder.HasQueryFilter(g => g.Ativo);

        builder.Property(g => g.CaminhoPasta).HasMaxLength(500).IsRequired();
        builder.Property(g => g.Mensagem).HasMaxLength(1000);
        builder.Property(g => g.DuracaoTotalSeg).HasPrecision(10, 3);

        builder.HasOne(g => g.Ideia)
            .WithMany(i => i.Gravacoes)
            .HasForeignKey(g => g.IdeiaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(g => g.Clipes)
            .WithOne(c => c.Gravacao)
            .HasForeignKey(c => c.GravacaoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
