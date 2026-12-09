using Cultiva.API.Domain.Entities.Viagens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ViagemCotacaoFixaConfiguration : IEntityTypeConfiguration<ViagemCotacaoFixa>
{
    public void Configure(EntityTypeBuilder<ViagemCotacaoFixa> builder)
    {
        builder.ToTable("ViagemCotacaoFixa");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Taxa).HasPrecision(18, 6).IsRequired();

        builder.HasOne(x => x.Projeto)
            .WithMany(p => p.CotacoesFixas)
            .HasForeignKey(x => x.ViagemProjetoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Moeda)
            .WithMany()
            .HasForeignKey(x => x.MoedaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Uma taxa fixa por moeda em cada viagem
        builder.HasIndex(x => new { x.ViagemProjetoId, x.MoedaId }).IsUnique();
    }
}
