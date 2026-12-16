using Cultiva.API.Domain.Entities.Viagens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

// Observação: o schema é criado pelo script viagens_schema.sql.
// Estas configurações mapeiam tabelas existentes; não gerar migrations para elas.
// CHECK constraints ficam só no SQL, por isso não são repetidos aqui.

public class ViagemCidadeConfiguration : IEntityTypeConfiguration<ViagemCidade>
{
    public void Configure(EntityTypeBuilder<ViagemCidade> builder)
    {
        builder.ToTable("ViagemCidade");

        builder.HasQueryFilter(c => c.Ativo);

        builder.Property(c => c.Pais).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Cidade).HasMaxLength(150).IsRequired();
        builder.Property(c => c.Ordem).IsRequired();
        builder.Property(c => c.Observacoes).HasMaxLength(1000);
        builder.Property(c => c.Endereco).HasMaxLength(400);

        builder.HasMany(c => c.Itens)
            .WithOne(i => i.Cidade)
            .HasForeignKey(i => i.ViagemCidadeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
