using Microsoft.EntityFrameworkCore;
using Cultiva.API.Domain.Entities;

namespace Cultiva.API.Infrastructure.Data.Context;

public class CultivaDbContext : DbContext
{
    public CultivaDbContext(DbContextOptions<CultivaDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<ProjectTask> Tasks => Set<ProjectTask>();
    public DbSet<ProjectDocument> Documents => Set<ProjectDocument>();
    public DbSet<ProjectStatusHistory> StatusHistory => Set<ProjectStatusHistory>();
    public DbSet<ProjectEvent> Events => Set<ProjectEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Chave composta para ProjectMember
        modelBuilder.Entity<ProjectMember>()
            .HasIndex(pm => new { pm.ProjectId, pm.UserId })
            .IsUnique();

        // Precisão para campos monetários
        modelBuilder.Entity<Project>()
            .Property(p => p.TotalBudget)
            .HasPrecision(18, 2);

        // Índices
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<Project>()
            .HasIndex(p => p.Status);

        modelBuilder.Entity<Project>()
            .HasIndex(p => p.OrganizationId);

        // Soft delete — filtros consistentes em toda a hierarquia
        modelBuilder.Entity<User>()
            .HasQueryFilter(u => u.IsActive);

        modelBuilder.Entity<Project>()
            .HasQueryFilter(p => p.IsActive);

        modelBuilder.Entity<Organization>()
            .HasQueryFilter(o => o.IsActive);

        modelBuilder.Entity<ProjectDocument>()
            .HasQueryFilter(d => d.IsActive && d.Project.IsActive);

        modelBuilder.Entity<ProjectMember>()
            .HasQueryFilter(m => m.IsActive && m.Project.IsActive);

        modelBuilder.Entity<ProjectTask>()
            .HasQueryFilter(t => t.IsActive && t.Project.IsActive);

        modelBuilder.Entity<ProjectEvent>()
            .HasQueryFilter(e => e.IsActive && e.CreatedBy.IsActive);

        modelBuilder.Entity<ProjectStatusHistory>()
            .HasQueryFilter(h => h.IsActive && h.ChangedBy.IsActive);

        // ✅ Correção dos ciclos de cascade delete

        // ProjectDocument: relação principal é com Project (cascade normal)
        // relação com UploadedBy quebra o ciclo — NoAction
        modelBuilder.Entity<ProjectDocument>()
            .HasOne(d => d.UploadedBy)
            .WithMany()
            .HasForeignKey(d => d.UploadedById)
            .OnDelete(DeleteBehavior.Restrict);

        // ProjectTask: AssigneeId é opcional e quebra ciclo com User
        modelBuilder.Entity<ProjectTask>()
            .HasOne(t => t.Assignee)
            .WithMany(u => u.AssignedTasks)
            .HasForeignKey(t => t.AssigneeId)
            .OnDelete(DeleteBehavior.Restrict);

        // ProjectTask: relação de subtarefa com ela mesma
        modelBuilder.Entity<ProjectTask>()
            .HasOne(t => t.ParentTask)
            .WithMany(t => t.SubTasks)
            .HasForeignKey(t => t.ParentTaskId)
            .OnDelete(DeleteBehavior.Restrict);

        // ProjectEvent: CreatedBy quebra ciclo com User
        modelBuilder.Entity<ProjectEvent>()
            .HasOne(e => e.CreatedBy)
            .WithMany()
            .HasForeignKey(e => e.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        // ProjectStatusHistory: ChangedBy quebra ciclo com User
        modelBuilder.Entity<ProjectStatusHistory>()
            .HasOne(h => h.ChangedBy)
            .WithMany()
            .HasForeignKey(h => h.ChangedById)
            .OnDelete(DeleteBehavior.Restrict);

        // ProjectMember: quebra ciclo — relação com User via Restrict
        modelBuilder.Entity<ProjectMember>()
            .HasOne(m => m.User)
            .WithMany(u => u.ProjectMemberships)
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Project: OwnerId quebra ciclo com User
        modelBuilder.Entity<Project>()
            .HasOne(p => p.Owner)
            .WithMany()
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
