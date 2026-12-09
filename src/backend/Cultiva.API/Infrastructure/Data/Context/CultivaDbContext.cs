using Cultiva.API.Domain.Entities;
using Cultiva.API.Domain.Entities.RedesSociais;
using Cultiva.API.Domain.Entities.Viagens;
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

    // Viagens
    public DbSet<Moeda> Moedas => Set<Moeda>();
    public DbSet<TipoTransporte> TiposTransporte => Set<TipoTransporte>();
    public DbSet<ViagemCategoria> ViagemCategorias => Set<ViagemCategoria>();
    public DbSet<CotacaoMoeda> CotacoesMoeda => Set<CotacaoMoeda>();
    public DbSet<ViagemProjeto> ViagensProjeto => Set<ViagemProjeto>();
    public DbSet<ViagemCotacaoFixa> ViagensCotacaoFixa => Set<ViagemCotacaoFixa>();
    public DbSet<ViagemCategoriaPlanejado> ViagensCategoriaPlanejado => Set<ViagemCategoriaPlanejado>();
    public DbSet<ViagemCidade> ViagensCidade => Set<ViagemCidade>();
    public DbSet<ViagemItem> ViagemItens => Set<ViagemItem>();
    public DbSet<ViagemItemTransporte> ViagemItensTransporte => Set<ViagemItemTransporte>();
    public DbSet<ViagemItemHospedagem> ViagemItensHospedagem => Set<ViagemItemHospedagem>();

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
