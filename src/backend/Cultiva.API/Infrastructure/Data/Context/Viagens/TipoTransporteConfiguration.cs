using Cultiva.API.Domain.Entities.Viagens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

// Observação: o schema é criado pelo script viagens_schema.sql.
// Estas configurações mapeiam tabelas existentes; não gerar migrations para elas.
// CHECK constraints ficam só no SQL, por isso não são repetidos aqui.

public class TipoTransporteConfiguration : IEntityTypeConfiguration<TipoTransporte>
{
    public void Configure(EntityTypeBuilder<TipoTransporte> builder)
    {
        builder.ToTable("TipoTransporte");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Nome).HasMaxLength(60).IsRequired();
        builder.HasIndex(x => x.Nome).IsUnique();
    }
}