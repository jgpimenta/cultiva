using Cultiva.API.Domain.Entities.Viagens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

// Observação: o schema é criado pelo script viagens_schema.sql.
// Estas configurações mapeiam tabelas existentes; não gerar migrations para elas.
// CHECK constraints ficam só no SQL, por isso não são repetidos aqui.

public class ViagemItemHospedagemConfiguration : IEntityTypeConfiguration<ViagemItemHospedagem>
{
    public void Configure(EntityTypeBuilder<ViagemItemHospedagem> builder)
    {
        builder.ToTable("ViagemItemHospedagem");

        builder.HasKey(h => h.ViagemItemId);
        builder.Property(h => h.ViagemItemId).ValueGeneratedNever();

        builder.HasQueryFilter(h => h.Item.Ativo);

        builder.Property(h => h.NomeLocal).HasMaxLength(200).IsRequired();
        builder.Property(h => h.Endereco).HasMaxLength(400);
        builder.Property(h => h.LinkReserva).HasMaxLength(2048);
        builder.Property(h => h.CheckIn).IsRequired();
        builder.Property(h => h.CheckOut).IsRequired();
    }
}
