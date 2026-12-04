using Cultiva.API.Domain.Entities.Viagens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

// Observação: o schema é criado pelo script viagens_schema.sql.
// Estas configurações mapeiam tabelas existentes; não gerar migrations para elas.
// CHECK constraints ficam só no SQL, por isso não são repetidos aqui.

public class ViagemItemTransporteConfiguration : IEntityTypeConfiguration<ViagemItemTransporte>
{
    public void Configure(EntityTypeBuilder<ViagemItemTransporte> builder)
    {
        builder.ToTable("ViagemItemTransporte");

        builder.HasKey(t => t.ViagemItemId);
        builder.Property(t => t.ViagemItemId).ValueGeneratedNever();

        // Segue o ciclo de vida do item pai (soft delete via Ativo do item)
        builder.HasQueryFilter(t => t.Item.Ativo);

        builder.Property(t => t.Origem).HasMaxLength(150).IsRequired();
        builder.Property(t => t.Destino).HasMaxLength(150).IsRequired();

        builder.HasOne(t => t.Tipo)
            .WithMany()
            .HasForeignKey(t => t.TipoTransporteId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}