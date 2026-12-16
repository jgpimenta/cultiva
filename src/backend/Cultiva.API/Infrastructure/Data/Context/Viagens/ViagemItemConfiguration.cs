using Cultiva.API.Domain.Entities.Viagens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

// Observação: o schema é criado pelo script viagens_schema.sql.
// Estas configurações mapeiam tabelas existentes; não gerar migrations para elas.
// CHECK constraints ficam só no SQL, por isso não são repetidos aqui.

public class ViagemItemConfiguration : IEntityTypeConfiguration<ViagemItem>
{
    public void Configure(EntityTypeBuilder<ViagemItem> builder)
    {
        builder.ToTable("ViagemItem");

        builder.HasQueryFilter(i => i.Ativo);

        builder.Property(i => i.Descricao).HasMaxLength(300).IsRequired();
        builder.Property(i => i.ValorOriginal).HasPrecision(18, 2).IsRequired();
        builder.Property(i => i.ValorBrlCongelado).HasPrecision(18, 2);
        builder.Property(i => i.Comprado).IsRequired();
        builder.Property(i => i.Desconsiderado).IsRequired().HasDefaultValue(false);
        builder.Property(i => i.Observacoes).HasMaxLength(1000);
        builder.Property(i => i.Link).HasMaxLength(2048);
        builder.Property(i => i.ComoChegar); // nvarchar(max)

        builder.HasOne(i => i.Categoria)
            .WithMany()
            .HasForeignKey(i => i.ViagemCategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Moeda)
            .WithMany()
            .HasForeignKey(i => i.MoedaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.CotacaoCongelada)
            .WithMany()
            .HasForeignKey(i => i.CotacaoCongeladaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Transporte)
            .WithOne(t => t.Item)
            .HasForeignKey<ViagemItemTransporte>(t => t.ViagemItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Hospedagem)
            .WithOne(h => h.Item)
            .HasForeignKey<ViagemItemHospedagem>(h => h.ViagemItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
