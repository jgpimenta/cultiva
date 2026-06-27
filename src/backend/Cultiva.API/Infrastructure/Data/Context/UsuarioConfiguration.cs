using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuario");

        // CPF: índice único filtrado — só aplica quando CPF não é nulo e não é vazio.
        // Isso permite múltiplos usuários sem CPF durante o cadastro inicial via Google,
        // mas impede duplicatas quando o CPF é efetivamente preenchido.
        builder.HasIndex(e => e.CPF)
            .IsUnique()
            .HasFilter("[CPF] IS NOT NULL AND [CPF] <> ''");

        builder.HasIndex(e => e.Email).IsUnique();
        builder.HasIndex(e => e.GoogleId).IsUnique();  // novo índice para busca eficiente

        builder.Property(e => e.Nome).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Email).IsRequired().HasMaxLength(254);
        builder.Property(e => e.CPF).HasMaxLength(11);
        builder.Property(e => e.GoogleId).HasMaxLength(50);
        builder.Property(e => e.AvatarUrl).HasMaxLength(2048);

        builder.HasQueryFilter(u => u.Ativo);
    }
}
