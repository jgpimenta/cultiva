using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ProjetoConfiguration : IEntityTypeConfiguration<Projeto>
{
    public void Configure(EntityTypeBuilder<Projeto> builder)
    {
        builder.ToTable("Projeto");

        builder.Property(p => p.Titulo).HasMaxLength(200).IsRequired();
        builder.Property(p => p.NumeroSalic).HasMaxLength(50);
        builder.Property(p => p.Descricao).HasMaxLength(2000);

        builder.HasIndex(p => p.NumeroSalic).IsUnique();
        builder.HasIndex(p => p.Status);
        builder.HasIndex(p => p.EmpresaId);
        builder.HasIndex(p => p.UsuarioId);
        builder.HasIndex(p => p.DtPrevistaInicio);
        builder.HasIndex(p => p.Prioridade);
        builder.HasIndex(p => new { p.EmpresaId, p.Status });

        builder.Property(p => p.Status).HasConversion(s => s.Value, v => ProjetoStatus.FromValue(v)).HasColumnName("Status");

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