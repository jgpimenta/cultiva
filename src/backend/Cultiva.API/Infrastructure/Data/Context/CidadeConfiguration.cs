using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Reflection.Emit;

public class CidadeConfiguration : IEntityTypeConfiguration<Cidade>
{
    public void Configure(EntityTypeBuilder<Cidade> builder)
    {
        builder.ToTable("Cidade");

        builder.Property(c => c.CodigoIBGE)
            .HasMaxLength(7)
            .IsFixedLength(); // vira CHAR(7) no banco em vez de VARCHAR

        builder.HasIndex(c => c.CodigoIBGE).IsUnique();
        builder.HasIndex(c => c.UF);
        builder.HasIndex(c => new { c.Nome, c.UF }).IsUnique();
        builder.Property(c => c.Area).HasPrecision(10, 2);

        builder.HasQueryFilter(u => u.Ativo);
    }
}
