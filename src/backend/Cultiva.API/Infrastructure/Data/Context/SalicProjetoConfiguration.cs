using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class SalicProjetoConfiguration : IEntityTypeConfiguration<SalicProjeto>
{
    public void Configure(EntityTypeBuilder<SalicProjeto> builder)
    {
        builder.ToTable("TB_SALIC_PROJETOS");

        builder.HasQueryFilter(o => o.Ativo);

        builder.Property(e => e.Nome).HasColumnName("nome");
        builder.Property(e => e.PRONAC).HasColumnName("PRONAC");
        builder.Property(e => e.Proponente).HasColumnName("proponente");
        builder.Property(e => e.Municipio).HasColumnName("municipio");
        builder.Property(e => e.Situacao).HasColumnName("situacao");
        builder.Property(e => e.IngestedAt).HasColumnName("ingested_at");
    }
}