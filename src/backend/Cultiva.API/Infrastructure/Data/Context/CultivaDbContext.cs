using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Entities.RedesSociais;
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
    public DbSet<RegistroLogin> RegistroLogins => Set<RegistroLogin>();
    public DbSet<PostagemRedeSocial> PostagensRedeSocial => Set<PostagemRedeSocial>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        //Comando para migration não criar a tabela no banco de dados, pois ela é criada por um script externo.
        //modelBuilder.Entity<DadosPython>()
        //    .ToTable("tabela_xpto", schema: "python_data")
        //    .Metadata.SetIsTableExcludedFromMigrations(true);


        base.OnModelCreating(modelBuilder);
    }
}
