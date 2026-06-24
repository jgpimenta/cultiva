using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ProjetoUsuarioConfiguration : IEntityTypeConfiguration<ProjetoUsuario>
{
    public void Configure(EntityTypeBuilder<ProjetoUsuario> builder)
    {
        builder.ToTable("ProjetoUsuario");

        builder.HasKey(pu => new { pu.ProjetoId, pu.UsuarioId });

        builder.HasQueryFilter(pu => pu.Projeto.Ativo);

        builder.HasOne(pu => pu.Projeto)
            .WithMany(p => p.UsuariosDoProjeto)
            .HasForeignKey(pu => pu.ProjetoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pu => pu.Usuario)
            .WithMany(u => u.ProjetoUsuarios)
            .HasForeignKey(pu => pu.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
