using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class EmpresaConfiguration : IEntityTypeConfiguration<Empresa>
{
    public void Configure(EntityTypeBuilder<Empresa> builder)
    {
        builder.ToTable("Empresa");

        builder.HasIndex(e => e.CNPJ).IsUnique();
        builder.HasIndex(e => e.Email).IsUnique();
        builder.HasIndex(e => e.NomeFantasia);

        builder.Property(e => e.RazaoSocial).IsRequired().HasMaxLength(200);
        builder.Property(e => e.NomeFantasia).IsRequired().HasMaxLength(200);
        builder.Property(e => e.CNPJ).HasMaxLength(18);
        builder.Property(e => e.Email).HasMaxLength(150);
        builder.Property(e => e.Telefone).HasMaxLength(20);
    }
}