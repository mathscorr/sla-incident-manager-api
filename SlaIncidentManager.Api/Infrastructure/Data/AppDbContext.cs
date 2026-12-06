using Microsoft.EntityFrameworkCore;
using SlaIncidentManager.Api.Domain.Entities;
using SlaIncidentManager.Api.Domain.Enums;

namespace SlaIncidentManager.Api.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<SlaRule> SlaRules => Set<SlaRule>();
    public DbSet<IncidentHistory> IncidentHistories => Set<IncidentHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<SlaRule>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Severity).IsUnique();
            entity.Property(e => e.Description).HasMaxLength(200);

            entity.HasData(
                new SlaRule { Id = 1, Severity = IncidentSeverity.Low, FirstResponseMinutes = 240, ResolutionMinutes = 1440, Description = "Baixa: 4h resposta / 24h resolução" },
                new SlaRule { Id = 2, Severity = IncidentSeverity.Medium, FirstResponseMinutes = 120, ResolutionMinutes = 480, Description = "Média: 2h resposta / 8h resolução" },
                new SlaRule { Id = 3, Severity = IncidentSeverity.High, FirstResponseMinutes = 30, ResolutionMinutes = 240, Description = "Alta: 30min resposta / 4h resolução" },
                new SlaRule { Id = 4, Severity = IncidentSeverity.Critical, FirstResponseMinutes = 15, ResolutionMinutes = 60, Description = "Crítica: 15min resposta / 1h resolução" }
            );
        });

        modelBuilder.Entity<Incident>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(150);
            entity.Property(e => e.Description).IsRequired().HasMaxLength(2000);
            entity.Property(e => e.SystemName).IsRequired().HasMaxLength(100);
        });

        modelBuilder.Entity<IncidentHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Note).HasMaxLength(1000);
            entity.Property(e => e.ChangedBy).HasMaxLength(100);

            entity.HasOne(h => h.Incident)
                  .WithMany(i => i.History)
                  .HasForeignKey(h => h.IncidentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}