using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class CidadeConfiguration : IEntityTypeConfiguration<Cidade>
{
    public void Configure(EntityTypeBuilder<Cidade> builder)
    {
        builder.ToTable("Cidade");

        builder.Property(c => c.Area).HasPrecision(12, 4);
        builder.Property(c => c.CodigoIBGE)
            .HasMaxLength(7)
            .IsUnicode(false)
            .IsFixedLength()
            .IsRequired();

        builder.HasIndex(c => c.CodigoIBGE).IsUnique();
        builder.HasIndex(c => c.UF);
        builder.HasIndex(c => new { c.Nome, c.UF }).IsUnique();
        

        builder.HasQueryFilter(c => c.Ativo);
    }
}
