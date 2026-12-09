using Cultiva.API.Domain.Entities.Viagens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ViagemCategoriaPlanejadoConfiguration : IEntityTypeConfiguration<ViagemCategoriaPlanejado>
{
    public void Configure(EntityTypeBuilder<ViagemCategoriaPlanejado> builder)
    {
        builder.ToTable("ViagemCategoriaPlanejado");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ValorPlanejado).HasPrecision(18, 2).IsRequired();

        builder.HasOne(x => x.Projeto)
            .WithMany()
            .HasForeignKey(x => x.ViagemProjetoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Categoria)
            .WithMany()
            .HasForeignKey(x => x.ViagemCategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Um valor planejado por categoria em cada viagem
        builder.HasIndex(x => new { x.ViagemProjetoId, x.ViagemCategoriaId }).IsUnique();
    }
}
