using Cultiva.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace Cultiva.API.Infrastructure.Data.Context;

public class CultivaDbContext : DbContext
{
    public CultivaDbContext(DbContextOptions<CultivaDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<Projeto> Projetos => Set<Projeto>();
    public DbSet<ProjetoUsuario> ProjetoUsuarios => Set<ProjetoUsuario>();
    public DbSet<ProjetoAtividade> Atividades => Set<ProjetoAtividade>();
    public DbSet<ProjetoDocumento> Documentos => Set<ProjetoDocumento>();
    public DbSet<ProjetoHistoricoStatus> HistoricoStatus => Set<ProjetoHistoricoStatus>();
    public DbSet<ProjetoEvento> Eventos => Set<ProjetoEvento>();

    public DbSet<Cidade> Cidades => Set<Cidade>();
    public DbSet<IndicadorCidade> IndicadorCidades => Set<IndicadorCidade>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }
}
