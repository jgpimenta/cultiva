using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ProjetoConfiguration : IEntityTypeConfiguration<Projeto>
{
    public void Configure(EntityTypeBuilder<Projeto> builder)
    {
        builder.ToTable("Projeto");

        builder.HasIndex(p => p.NumeroSalic).IsUnique();
        builder.HasIndex(p => p.Status);
        builder.HasIndex(p => p.EmpresaId);

        builder.HasQueryFilter(p => p.Ativo);

        builder.HasOne(p => p.Empresa)
            .WithMany(e => e.Projetos)
            .HasForeignKey(p => p.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Proprietario)
            .WithMany()
            .HasForeignKey(p => p.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.UsuariosDoProjeto)
            .WithOne(pm => pm.Projeto)
            .HasForeignKey(pm => pm.ProjetoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.AtividadesDoProjeto)
            .WithOne(pm => pm.Projeto)
            .HasForeignKey(pm => pm.ProjetoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Documentos)
            .WithOne(pm => pm.Projeto)
            .HasForeignKey(pm => pm.ProjetoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Eventos)
            .WithOne(pm => pm.Projeto)
            .HasForeignKey(pm => pm.ProjetoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.HistoricoDoStatus)
            .WithOne(pm => pm.Projeto)
            .HasForeignKey(pm => pm.ProjetoId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}