using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ProjetoDocumentoConfiguration : IEntityTypeConfiguration<ProjetoDocumento>
{
    public void Configure(EntityTypeBuilder<ProjetoDocumento> builder)
    {
        builder.ToTable("ProjetoDocumento");

        builder.HasQueryFilter(d => d.Ativo && d.Projeto.Ativo);

        builder.HasOne(d => d.Usuario)
            .WithMany()
            .HasForeignKey(d => d.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
