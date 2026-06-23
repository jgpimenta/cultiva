using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ProjetoEventoConfiguration : IEntityTypeConfiguration<ProjetoEvento>
{
    public void Configure(EntityTypeBuilder<ProjetoEvento> builder)
    {
        builder.ToTable("ProjetoEvento");

        builder.HasQueryFilter(e => e.Ativo && e.Usuario.Ativo);

        builder.HasOne(e => e.Usuario)
            .WithMany()
            .HasForeignKey(e => e.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
