using Cultiva.API.Domain.Entities.Viagens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ViagemDeslocamentoConfiguration : IEntityTypeConfiguration<ViagemDeslocamento>
{
    public void Configure(EntityTypeBuilder<ViagemDeslocamento> builder)
    {
        builder.ToTable("ViagemDeslocamento");

        builder.HasQueryFilter(d => d.Ativo);

        builder.Property(d => d.LocalSaida).HasMaxLength(300).IsRequired();
        builder.Property(d => d.LocalChegada).HasMaxLength(300).IsRequired();
        builder.Property(d => d.DataHoraSaida).HasColumnType("datetime2(0)");
        builder.Property(d => d.DataHoraChegada).HasColumnType("datetime2(0)");
        builder.Property(d => d.Observacoes).HasMaxLength(1000);

        builder.HasOne(d => d.Projeto)
            .WithMany(p => p.Deslocamentos)
            .HasForeignKey(d => d.ViagemProjetoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Tipo)
            .WithMany()
            .HasForeignKey(d => d.TipoTransporteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => new { d.ViagemProjetoId, d.Ordem });
    }
}
