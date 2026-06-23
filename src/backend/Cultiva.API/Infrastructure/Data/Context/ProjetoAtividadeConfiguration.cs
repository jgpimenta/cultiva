using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ProjetoAtividadeConfiguration : IEntityTypeConfiguration<ProjetoAtividade>
{
    public void Configure(EntityTypeBuilder<ProjetoAtividade> builder)
    {
        builder.ToTable("ProjetoAtividade");

        builder.HasQueryFilter(t => t.Ativo && t.Projeto.Ativo);

        builder.HasOne(t => t.Responsavel)
            .WithMany(u => u.ResponsavelAtividades)
            .HasForeignKey(t => t.ResponsavelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.AtividadeFilho)
            .WithMany(t => t.AtividadesFilhos)
            .HasForeignKey(t => t.AtividadeFilhoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
