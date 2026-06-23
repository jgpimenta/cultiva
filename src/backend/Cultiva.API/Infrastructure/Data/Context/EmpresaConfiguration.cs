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

        builder.HasQueryFilter(o => o.Ativo);

        builder.Property(e => e.RazaoSocial).IsRequired().HasMaxLength(200);
        builder.Property(e => e.NomeFantasia).IsRequired().HasMaxLength(200);
        builder.Property(e => e.CNPJ).HasMaxLength(14);
        builder.Property(e => e.TelefoneComercial).HasMaxLength(10);
        builder.Property(e => e.Whatsapp).HasMaxLength(20);
        builder.Property(e => e.InscricaoEstadual).HasMaxLength(15);
        builder.Property(e => e.Email).HasMaxLength(254);
        builder.Property(e => e.Site).HasMaxLength(2048);
        builder.Property(e => e.Instagram).HasMaxLength(100);
        builder.Property(e => e.Facebook).HasMaxLength(100);
        builder.Property(e => e.Linkedin).HasMaxLength(100);
        builder.Property(e => e.TikTok).HasMaxLength(100);
    }
}