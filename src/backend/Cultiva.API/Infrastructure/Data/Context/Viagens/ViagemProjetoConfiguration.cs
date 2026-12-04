using Cultiva.API.Domain.Entities.Viagens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

// Observação: o schema é criado pelo script viagens_schema.sql.
// Estas configurações mapeiam tabelas existentes; não gerar migrations para elas.
// CHECK constraints ficam só no SQL, por isso não são repetidos aqui.

public class ViagemProjetoConfiguration : IEntityTypeConfiguration<ViagemProjeto>
{
    public void Configure(EntityTypeBuilder<ViagemProjeto> builder)
    {
        builder.ToTable("ViagemProjeto");

        builder.HasQueryFilter(p => p.Ativo);

        builder.Property(p => p.Nome).HasMaxLength(150).IsRequired();

        builder.HasOne(p => p.Usuario)
            .WithMany()
            .HasForeignKey(p => p.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Cidades)
            .WithOne(c => c.Projeto)
            .HasForeignKey(c => c.ViagemProjetoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Itens)
            .WithOne(i => i.Projeto)
            .HasForeignKey(i => i.ViagemProjetoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
