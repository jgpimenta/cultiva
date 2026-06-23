using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuario");

        builder.HasIndex(e => e.CPF).IsUnique();
        builder.HasIndex(e => e.Email).IsUnique();

        builder.HasQueryFilter(u => u.Ativo);
    }
}
