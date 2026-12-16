using Cultiva.API.Domain.Entities.Viagens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ViagemCidadeAtividadeConfiguration : IEntityTypeConfiguration<ViagemCidadeAtividade>
{
    public void Configure(EntityTypeBuilder<ViagemCidadeAtividade> builder)
    {
        builder.ToTable("ViagemCidadeAtividade");

        builder.HasQueryFilter(a => a.Ativo);

        builder.Property(a => a.Nome).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Endereco).HasMaxLength(400);

        builder.HasOne(a => a.Cidade)
            .WithMany(c => c.Atividades)
            .HasForeignKey(a => a.ViagemCidadeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.ViagemCidadeId, a.Ordem });
    }
}
