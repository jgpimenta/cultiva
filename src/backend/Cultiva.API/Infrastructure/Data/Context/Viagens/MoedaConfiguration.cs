using Cultiva.API.Domain.Entities.Viagens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

// Observação: o schema é criado pelo script viagens_schema.sql.
// Estas configurações mapeiam tabelas existentes; não gerar migrations para elas.
// CHECK constraints ficam só no SQL, por isso não são repetidos aqui.

public class MoedaConfiguration : IEntityTypeConfiguration<Moeda>
{
    public void Configure(EntityTypeBuilder<Moeda> builder)
    {
        builder.ToTable("Moeda");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Codigo).HasColumnType("char(3)").IsRequired();
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.Property(x => x.Nome).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Simbolo).HasMaxLength(5).IsRequired();
    }
}
