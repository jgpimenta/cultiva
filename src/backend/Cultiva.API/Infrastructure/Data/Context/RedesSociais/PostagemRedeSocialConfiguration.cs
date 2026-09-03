using Cultiva.API.Domain.Entities.RedesSociais;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class PostagemRedeSocialConfiguration : IEntityTypeConfiguration<PostagemRedeSocial>
{
    public void Configure(EntityTypeBuilder<PostagemRedeSocial> builder)
    {
        builder.ToTable("PostagemRedeSocial");

        builder.Property(p => p.Titulo).HasMaxLength(200).IsRequired();
        builder.Property(p => p.TemaPauta).HasMaxLength(2000);
        builder.Property(p => p.CTA).HasMaxLength(100);
        builder.Property(p => p.Link).HasMaxLength(200);
        builder.Property(p => p.Legenda).HasMaxLength(2000);

        builder.HasIndex(p => p.ProjetoId);
        builder.HasIndex(p => p.RedeSocial);
        builder.HasIndex(p => p.Status);
        builder.HasIndex(p => p.DtPublicacao);

        builder.HasQueryFilter(p => p.Ativo);

        builder.HasOne(p => p.Projeto)
            .WithMany()
            .HasForeignKey(p => p.ProjetoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}