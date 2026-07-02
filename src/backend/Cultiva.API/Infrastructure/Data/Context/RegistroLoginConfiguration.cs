using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class RegistroLoginConfiguration : IEntityTypeConfiguration<RegistroLogin>
{
    public void Configure(EntityTypeBuilder<RegistroLogin> builder)
    {
        builder.ToTable("RegistroLogin");

        builder.HasKey(e => e.Id);

        builder.HasIndex(rl => rl.UsuarioId);
        builder.HasIndex(rl => rl.DtLogin);

        builder.Property(e => e.Id).ValueGeneratedOnAdd();
        builder.Property(e => e.IpAddress).IsRequired().HasMaxLength(45);
        builder.Property(e => e.Observacoes).HasMaxLength(500);
        builder.Property(e => e.DtLogin).IsRequired();

        builder.HasOne(rl => rl.Usuario)
            .WithMany(u => u.UsuariosLogins)
            .HasForeignKey(rl => rl.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
