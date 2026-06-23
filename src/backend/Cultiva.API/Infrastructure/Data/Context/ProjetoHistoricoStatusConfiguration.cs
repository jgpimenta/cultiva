using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ProjetoHistoricoStatusConfiguration : IEntityTypeConfiguration<ProjetoHistoricoStatus>
{
    public void Configure(EntityTypeBuilder<ProjetoHistoricoStatus> builder)
    {
        builder.ToTable("ProjetoHistoricoStatus");

        builder.HasQueryFilter(h => h.Ativo && h.Usuario.Ativo);

        builder.HasOne(h => h.Usuario)
            .WithMany()
            .HasForeignKey(h => h.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
