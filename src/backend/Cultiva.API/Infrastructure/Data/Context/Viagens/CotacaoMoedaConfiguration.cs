using Cultiva.API.Domain.Entities.Viagens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

// Observação: o schema é criado pelo script viagens_schema.sql.
// Estas configurações mapeiam tabelas existentes; não gerar migrations para elas.
// CHECK constraints ficam só no SQL, por isso não são repetidos aqui.

public class CotacaoMoedaConfiguration : IEntityTypeConfiguration<CotacaoMoeda>
{
    public void Configure(EntityTypeBuilder<CotacaoMoeda> builder)
    {
        builder.ToTable("CotacaoMoeda");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Taxa).HasPrecision(18, 6).IsRequired();
        builder.Ignore(x => x.EhFixa);
        builder.Property(x => x.DataHoraRegistro).IsRequired();
        builder.Property(x => x.DtCriacao).IsRequired();

        builder.HasOne(x => x.Moeda)
            .WithMany()
            .HasForeignKey(x => x.MoedaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Usuario)
            .WithMany()
            .HasForeignKey(x => x.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        // Índice do script: (MoedaId, DataHoraRegistro DESC)
        builder.HasIndex(x => new { x.MoedaId, x.DataHoraRegistro })
            .IsDescending(false, true);
    }
}