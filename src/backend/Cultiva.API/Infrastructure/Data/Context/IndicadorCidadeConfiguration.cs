using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Reflection.Emit;

public class IndicadorCidadeConfiguration : IEntityTypeConfiguration<IndicadorCidade>
{
    public void Configure(EntityTypeBuilder<IndicadorCidade> builder)
    {
        builder.ToTable("IndicadorCidade");

        builder.Property(e => e.DensidadeDemografica).HasPrecision(18, 4);
        builder.Property(e => e.IDHM).HasPrecision(18, 4);
        builder.Property(e => e.IndiceDeficitCultural).HasPrecision(18, 4);
        builder.Property(e => e.IndicePotencialCultural).HasPrecision(18, 4);
        builder.Property(e => e.PercPopulacao0a14).HasPrecision(18, 4);
        builder.Property(e => e.PercPopulacao15a24).HasPrecision(18, 4);
        builder.Property(e => e.PercPopulacao25a44).HasPrecision(18, 4);
        builder.Property(e => e.PercPopulacao45a64).HasPrecision(18, 4);
        builder.Property(e => e.PercPopulacao65mais).HasPrecision(18, 4);
        builder.Property(e => e.RendaMediaPerCapita).HasPrecision(18, 4);

        builder.HasOne(i => i.Cidade)
            .WithMany(c => c.Indicadores)
            .HasForeignKey(i => i.CidadeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(i => i.Ativo);
    }
}
