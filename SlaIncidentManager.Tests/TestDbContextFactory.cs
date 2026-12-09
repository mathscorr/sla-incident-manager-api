using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SlaIncidentManager.Api.Domain.Entities;
using SlaIncidentManager.Api.Domain.Enums;
using SlaIncidentManager.Api.Infrastructure.Data;

namespace SlaIncidentManager.Tests;

public sealed class TestDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;
    public AppDbContext Context { get; }

    public TestDbContextFactory()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new AppDbContext(options);
        Context.Database.EnsureCreated();

        SeedSlaRules(Context);
    }

    private static void SeedSlaRules(AppDbContext context)
    {
        if (context.SlaRules.Any())
            return;

        context.SlaRules.AddRange(
            new SlaRule { Severity = IncidentSeverity.Low, FirstResponseMinutes = 240, ResolutionMinutes = 1440 },
            new SlaRule { Severity = IncidentSeverity.Medium, FirstResponseMinutes = 120, ResolutionMinutes = 480 },
            new SlaRule { Severity = IncidentSeverity.High, FirstResponseMinutes = 30, ResolutionMinutes = 240 },
            new SlaRule { Severity = IncidentSeverity.Critical, FirstResponseMinutes = 15, ResolutionMinutes = 60 }
        );

        context.SaveChanges();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}