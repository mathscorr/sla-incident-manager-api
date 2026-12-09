using Microsoft.EntityFrameworkCore;
using SlaIncidentManager.Api.Application.DTOs;
using SlaIncidentManager.Api.Application.Services;
using SlaIncidentManager.Api.Domain.Enums;

namespace SlaIncidentManager.Tests;

public class IncidentServiceTests
{
    [Fact]
    public async Task CreateAsync_ShouldCreateIncidentWithOpenStatusAndCalculatedSla()
    {
        using var factory = new TestDbContextFactory();
        var service = new IncidentService(factory.Context);

        var dto = new CreateIncidentDto(
            Title: "  Falha crítica no pagamento  ",
            Description: "Gateway retornando timeout.",
            SystemName: "PaymentApi",
            Severity: IncidentSeverity.Critical
        );

        var result = await service.CreateAsync(dto);

        Assert.True(result.Id > 0);
        Assert.Equal("Falha crítica no pagamento", result.Title);
        Assert.Equal(IncidentStatus.Open, result.Status);
        Assert.Equal(IncidentSeverity.Critical, result.Severity);
        Assert.Single(result.History);
        Assert.True(result.FirstResponseDueUtc > result.CreatedAtUtc);
        Assert.True(result.ResolutionDueUtc > result.FirstResponseDueUtc);
    }

    [Theory]
    [InlineData("   ", "Descrição válida", "SystemApi")]
    [InlineData("Título válido", "   ", "SystemApi")]
    [InlineData("Título válido", "Descrição válida", "   ")]
    public async Task CreateAsync_ShouldThrowArgumentException_WhenFieldsAreWhitespace(
        string title,
        string description,
        string systemName)
    {
        using var factory = new TestDbContextFactory();
        var service = new IncidentService(factory.Context);

        var dto = new CreateIncidentDto(title, description, systemName, IncidentSeverity.Low);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(dto));
    }

    [Fact]
    public async Task PauseAsync_WhenIncidentIsStillOpen_ShouldThrowInvalidOperationException()
    {
        using var factory = new TestDbContextFactory();
        var service = new IncidentService(factory.Context);

        var created = await service.CreateAsync(new CreateIncidentDto(
            "Incidente em aberto",
            "Aguardando início do atendimento.",
            "BillingService",
            IncidentSeverity.Medium
        ));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.PauseAsync(created.Id, new PauseIncidentDto("Tentativa inválida", "Matheus")));
    }

    [Fact]
    public async Task FullLifecycle_OpenToClosed_ShouldUpdateStatusAndHistory()
    {
        using var factory = new TestDbContextFactory();
        var service = new IncidentService(factory.Context);

        var created = await service.CreateAsync(new CreateIncidentDto(
            "Erro de sincronização",
            "Fila parou de processar eventos.",
            "SyncWorker",
            IncidentSeverity.High
        ));

        var started = await service.StartAsync(created.Id, new StartIncidentDto("Iniciado", "Matheus"));
        Assert.Equal(IncidentStatus.InProgress, started.Status);
        Assert.NotNull(started.FirstRespondedAtUtc);

        var paused = await service.PauseAsync(created.Id, new PauseIncidentDto("Pausado", "Matheus"));
        Assert.Equal(IncidentStatus.Paused, paused.Status);
        Assert.NotNull(paused.PausedAtUtc);

        var resumed = await service.ResumeAsync(created.Id, new ResumeIncidentDto("Retomado", "Matheus"));
        Assert.Equal(IncidentStatus.InProgress, resumed.Status);
        Assert.Null(resumed.PausedAtUtc);

        var resolved = await service.ResolveAsync(created.Id, new ResolveIncidentDto("Resolvido", "Matheus"));
        Assert.Equal(IncidentStatus.Resolved, resolved.Status);
        Assert.NotNull(resolved.ResolvedAtUtc);

        var closed = await service.CloseAsync(created.Id, new CloseIncidentDto("Encerrado", "Matheus"));
        Assert.Equal(IncidentStatus.Closed, closed.Status);
        Assert.Equal(6, closed.History.Count);
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ShouldReturnNull()
    {
        using var factory = new TestDbContextFactory();
        var service = new IncidentService(factory.Context);

        var result = await service.GetByIdAsync(9999);

        Assert.Null(result);
    }

    [Theory]
    [InlineData("start")]
    [InlineData("pause")]
    [InlineData("resume")]
    [InlineData("resolve")]
    [InlineData("close")]
    public async Task Actions_WhenIncidentDoesNotExist_ShouldThrowKeyNotFoundException(string action)
    {
        using var factory = new TestDbContextFactory();
        var service = new IncidentService(factory.Context);
        const int nonExistentId = 9999;

        Func<Task> act = action switch
        {
            "start" => () => service.StartAsync(nonExistentId, new StartIncidentDto("Nota", "Matheus")),
            "pause" => () => service.PauseAsync(nonExistentId, new PauseIncidentDto("Nota", "Matheus")),
            "resume" => () => service.ResumeAsync(nonExistentId, new ResumeIncidentDto("Nota", "Matheus")),
            "resolve" => () => service.ResolveAsync(nonExistentId, new ResolveIncidentDto("Nota", "Matheus")),
            "close" => () => service.CloseAsync(nonExistentId, new CloseIncidentDto("Nota", "Matheus")),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };

        await Assert.ThrowsAsync<KeyNotFoundException>(act);
    }

    [Fact]
    public async Task InvalidTransitionsFromOpenAndClosed_ShouldThrowInvalidOperationException()
    {
        using var factory = new TestDbContextFactory();
        var service = new IncidentService(factory.Context);

        var openIncident = await service.CreateAsync(new CreateIncidentDto(
            "Incidente Open",
            "Aguardando início",
            "AuthApi",
            IncidentSeverity.Low
        ));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CloseAsync(openIncident.Id, new CloseIncidentDto("Fechar direto", "Matheus")));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ResumeAsync(openIncident.Id, new ResumeIncidentDto("Retomar sem pausa", "Matheus")));

        var closedIncident = await service.CreateAsync(new CreateIncidentDto(
            "Incidente Closed",
            "Ciclo completo até encerramento",
            "AuthApi",
            IncidentSeverity.Medium
        ));

        await service.StartAsync(closedIncident.Id, new StartIncidentDto("Início", "Matheus"));
        await service.ResolveAsync(closedIncident.Id, new ResolveIncidentDto("Resolvido", "Matheus"));
        await service.CloseAsync(closedIncident.Id, new CloseIncidentDto("Encerrado", "Matheus"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.StartAsync(closedIncident.Id, new StartIncidentDto("Reabrir", "Matheus")));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.PauseAsync(closedIncident.Id, new PauseIncidentDto("Pausar fechado", "Matheus")));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ResolveAsync(closedIncident.Id, new ResolveIncidentDto("Resolver fechado", "Matheus")));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CloseAsync(closedIncident.Id, new CloseIncidentDto("Fechar de novo", "Matheus")));
    }

    [Fact]
    public async Task ResumeAsync_AfterSimulatedPause_ShouldIncreaseTotalPausedMinutesAndExtendResolutionDue()
    {
        using var factory = new TestDbContextFactory();
        var service = new IncidentService(factory.Context);

        var created = await service.CreateAsync(new CreateIncidentDto(
            "Lentidão no banco",
            "Queries demorando acima do normal",
            "OrdersDb",
            IncidentSeverity.High
        ));

        await service.StartAsync(created.Id, new StartIncidentDto("Iniciado", "Matheus"));
        var paused = await service.PauseAsync(created.Id, new PauseIncidentDto("Aguardando DBA", "Matheus"));

        var originalResolutionDue = paused.ResolutionDueUtc;

        var entity = await factory.Context.Incidents.FirstAsync(i => i.Id == created.Id);
        entity.PausedAtUtc = DateTime.UtcNow.AddMinutes(-15);
        await factory.Context.SaveChangesAsync();

        var resumed = await service.ResumeAsync(created.Id, new ResumeIncidentDto("DBA respondeu", "Matheus"));

        Assert.Equal(IncidentStatus.InProgress, resumed.Status);
        Assert.Null(resumed.PausedAtUtc);
        Assert.InRange(resumed.TotalPausedMinutes, 14, 16);
        Assert.True(resumed.ResolutionDueUtc > originalResolutionDue);
    }

    [Fact]
    public async Task StartAsync_WithNullNoteAndBlankChangedBy_ShouldUseDefaultNoteAndSystemUser()
    {
        using var factory = new TestDbContextFactory();
        var service = new IncidentService(factory.Context);

        var created = await service.CreateAsync(new CreateIncidentDto(
            "Falha intermitente",
            "Erro 502 esporádico",
            "GatewayApi",
            IncidentSeverity.Low
        ));

        var started = await service.StartAsync(created.Id, new StartIncidentDto(null, "   "));

        var lastEntry = started.History.Last();
        Assert.Equal("Atendimento iniciado.", lastEntry.Note);
        Assert.Equal("System", lastEntry.ChangedBy);
    }
}