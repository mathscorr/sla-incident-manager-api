using Microsoft.EntityFrameworkCore;
using SlaIncidentManager.Api.Application.DTOs;
using SlaIncidentManager.Api.Domain.Entities;
using SlaIncidentManager.Api.Domain.Enums;
using SlaIncidentManager.Api.Infrastructure.Data;

namespace SlaIncidentManager.Api.Application.Services;

public class IncidentService : IIncidentService
{
    private readonly AppDbContext _context;

    public IncidentService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IncidentResponseDto> CreateAsync(CreateIncidentDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Title) ||
            string.IsNullOrWhiteSpace(dto.Description) ||
            string.IsNullOrWhiteSpace(dto.SystemName))
        {
            throw new ArgumentException("Title, Description e SystemName não podem ser vazios ou conter apenas espaços.");
        }

        var rule = await _context.SlaRules
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Severity == dto.Severity, cancellationToken)
            ?? throw new InvalidOperationException($"Nenhuma regra de SLA encontrada para a severidade '{dto.Severity}'.");

        var nowUtc = DateTime.UtcNow;

        var incident = new Incident
        {
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            SystemName = dto.SystemName.Trim(),
            Severity = dto.Severity,
            Status = IncidentStatus.Open,
            CreatedAtUtc = nowUtc,
            FirstResponseDueUtc = nowUtc.AddMinutes(rule.FirstResponseMinutes),
            ResolutionDueUtc = nowUtc.AddMinutes(rule.ResolutionMinutes),
            TotalPausedMinutes = 0
        };

        incident.History.Add(new IncidentHistory
        {
            PreviousStatus = null,
            NewStatus = IncidentStatus.Open,
            Note = "Incidente aberto e SLA calculado.",
            ChangedBy = "System",
            ChangedAtUtc = nowUtc
        });

        _context.Incidents.Add(incident);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToResponseDto(incident, nowUtc);
    }

    public async Task<IReadOnlyList<IncidentResponseDto>> GetAllAsync(
        IncidentStatus? status = null,
        IncidentSeverity? severity = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Incidents
            .AsNoTracking()
            .Include(i => i.History)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(i => i.Status == status.Value);

        if (severity.HasValue)
            query = query.Where(i => i.Severity == severity.Value);

        var incidents = await query
            .OrderByDescending(i => i.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var nowUtc = DateTime.UtcNow;
        return incidents.Select(i => MapToResponseDto(i, nowUtc)).ToList();
    }

    public async Task<IncidentResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var incident = await _context.Incidents
            .AsNoTracking()
            .Include(i => i.History)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        return incident is null ? null : MapToResponseDto(incident, DateTime.UtcNow);
    }

    public async Task<IncidentResponseDto> StartAsync(int id, StartIncidentDto? dto = null, CancellationToken cancellationToken = default)
    {
        var incident = await GetIncidentForUpdateAsync(id, cancellationToken);
        EnsureCanTransition(incident.Status, IncidentStatus.InProgress);

        var nowUtc = DateTime.UtcNow;
        var previousStatus = incident.Status;

        incident.Status = IncidentStatus.InProgress;
        incident.FirstRespondedAtUtc ??= nowUtc;

        AddHistory(
            incident,
            previousStatus,
            IncidentStatus.InProgress,
            string.IsNullOrWhiteSpace(dto?.Note) ? "Atendimento iniciado." : dto.Note.Trim(),
            dto?.ChangedBy,
            nowUtc);

        await _context.SaveChangesAsync(cancellationToken);
        return MapToResponseDto(incident, nowUtc);
    }

    public async Task<IncidentResponseDto> PauseAsync(int id, PauseIncidentDto? dto = null, CancellationToken cancellationToken = default)
    {
        var incident = await GetIncidentForUpdateAsync(id, cancellationToken);
        EnsureCanTransition(incident.Status, IncidentStatus.Paused);

        if (incident.PausedAtUtc.HasValue)
            throw new InvalidOperationException("O incidente já possui uma pausa ativa.");

        var nowUtc = DateTime.UtcNow;
        var previousStatus = incident.Status;

        incident.Status = IncidentStatus.Paused;
        incident.PausedAtUtc = nowUtc;
        incident.FirstRespondedAtUtc ??= nowUtc;

        AddHistory(
            incident,
            previousStatus,
            IncidentStatus.Paused,
            string.IsNullOrWhiteSpace(dto?.Note) ? "SLA pausado." : dto.Note.Trim(),
            dto?.ChangedBy,
            nowUtc);

        await _context.SaveChangesAsync(cancellationToken);
        return MapToResponseDto(incident, nowUtc);
    }

    public async Task<IncidentResponseDto> ResumeAsync(int id, ResumeIncidentDto? dto = null, CancellationToken cancellationToken = default)
    {
        var incident = await GetIncidentForUpdateAsync(id, cancellationToken);
        EnsureCanTransition(incident.Status, IncidentStatus.InProgress);

        if (!incident.PausedAtUtc.HasValue)
            throw new InvalidOperationException("O incidente não está pausado para ser retomado.");

        var nowUtc = DateTime.UtcNow;
        var pausedDuration = nowUtc - incident.PausedAtUtc.Value;
        var pausedMinutes = Math.Max(0, (int)Math.Round(pausedDuration.TotalMinutes));

        incident.TotalPausedMinutes += pausedMinutes;
        incident.ResolutionDueUtc = incident.ResolutionDueUtc.AddMinutes(pausedMinutes);
        incident.PausedAtUtc = null;
        incident.Status = IncidentStatus.InProgress;

        AddHistory(
            incident,
            IncidentStatus.Paused,
            IncidentStatus.InProgress,
            string.IsNullOrWhiteSpace(dto?.Note)
                ? $"Atendimento retomado (tempo pausado adicionado: {pausedMinutes} min)."
                : $"{dto.Note.Trim()} (tempo pausado: {pausedMinutes} min).",
            dto?.ChangedBy,
            nowUtc);

        await _context.SaveChangesAsync(cancellationToken);
        return MapToResponseDto(incident, nowUtc);
    }

    public async Task<IncidentResponseDto> ResolveAsync(int id, ResolveIncidentDto? dto = null, CancellationToken cancellationToken = default)
    {
        var incident = await GetIncidentForUpdateAsync(id, cancellationToken);
        EnsureCanTransition(incident.Status, IncidentStatus.Resolved);

        var nowUtc = DateTime.UtcNow;
        var previousStatus = incident.Status;

        if (previousStatus == IncidentStatus.Paused && incident.PausedAtUtc.HasValue)
        {
            var pausedMinutes = Math.Max(0, (int)Math.Round((nowUtc - incident.PausedAtUtc.Value).TotalMinutes));
            incident.TotalPausedMinutes += pausedMinutes;
            incident.ResolutionDueUtc = incident.ResolutionDueUtc.AddMinutes(pausedMinutes);
            incident.PausedAtUtc = null;
        }

        incident.FirstRespondedAtUtc ??= nowUtc;
        incident.ResolvedAtUtc = nowUtc;
        incident.Status = IncidentStatus.Resolved;

        AddHistory(
            incident,
            previousStatus,
            IncidentStatus.Resolved,
            string.IsNullOrWhiteSpace(dto?.Note) ? "Incidente resolvido." : dto.Note.Trim(),
            dto?.ChangedBy,
            nowUtc);

        await _context.SaveChangesAsync(cancellationToken);
        return MapToResponseDto(incident, nowUtc);
    }

    public async Task<IncidentResponseDto> CloseAsync(int id, CloseIncidentDto? dto = null, CancellationToken cancellationToken = default)
    {
        var incident = await GetIncidentForUpdateAsync(id, cancellationToken);
        EnsureCanTransition(incident.Status, IncidentStatus.Closed);

        var nowUtc = DateTime.UtcNow;
        var previousStatus = incident.Status;
        incident.Status = IncidentStatus.Closed;

        AddHistory(
            incident,
            previousStatus,
            IncidentStatus.Closed,
            string.IsNullOrWhiteSpace(dto?.Note) ? "Incidente encerrado." : dto.Note.Trim(),
            dto?.ChangedBy,
            nowUtc);

        await _context.SaveChangesAsync(cancellationToken);
        return MapToResponseDto(incident, nowUtc);
    }

    private async Task<Incident> GetIncidentForUpdateAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.Incidents
            .Include(i => i.History)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Incidente com Id {id} não encontrado.");
    }

    private static void EnsureCanTransition(IncidentStatus current, IncidentStatus target)
    {
        var allowed = (current, target) switch
        {
            (IncidentStatus.Open, IncidentStatus.InProgress) => true,
            (IncidentStatus.InProgress, IncidentStatus.Paused) => true,
            (IncidentStatus.InProgress, IncidentStatus.Resolved) => true,
            (IncidentStatus.Paused, IncidentStatus.InProgress) => true,
            (IncidentStatus.Resolved, IncidentStatus.Closed) => true,
            _ => false
        };

        if (!allowed)
            throw new InvalidOperationException($"Transição de estado inválida: '{current}' -> '{target}'.");
    }

    private static void AddHistory(
        Incident incident,
        IncidentStatus? previousStatus,
        IncidentStatus newStatus,
        string note,
        string? changedBy,
        DateTime changedAtUtc)
    {
        incident.History.Add(new IncidentHistory
        {
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            Note = note,
            ChangedBy = string.IsNullOrWhiteSpace(changedBy) ? "System" : changedBy.Trim(),
            ChangedAtUtc = changedAtUtc
        });
    }

    private static int CalculateActiveElapsedMinutes(Incident incident, DateTime nowUtc)
    {
        var endReference = incident.ResolvedAtUtc
            ?? (incident.Status == IncidentStatus.Paused && incident.PausedAtUtc.HasValue
                ? incident.PausedAtUtc.Value
                : nowUtc);

        var totalMinutes = Math.Max(0, (endReference - incident.CreatedAtUtc).TotalMinutes);
        var activeMinutes = totalMinutes - incident.TotalPausedMinutes;
        return Math.Max(0, (int)Math.Round(activeMinutes));
    }

    private static IncidentResponseDto MapToResponseDto(Incident incident, DateTime nowUtc)
    {
        var historyDtos = incident.History
            .OrderBy(h => h.ChangedAtUtc)
            .ThenBy(h => h.Id)
            .Select(h => new IncidentHistoryDto(
                h.Id,
                h.PreviousStatus,
                h.NewStatus,
                h.Note,
                h.ChangedBy,
                h.ChangedAtUtc))
            .ToList();

        return new IncidentResponseDto(
            incident.Id,
            incident.Title,
            incident.Description,
            incident.SystemName,
            incident.Severity,
            incident.Status,
            incident.CreatedAtUtc,
            incident.FirstResponseDueUtc,
            incident.ResolutionDueUtc,
            incident.FirstRespondedAtUtc,
            incident.ResolvedAtUtc,
            incident.PausedAtUtc,
            incident.TotalPausedMinutes,
            CalculateActiveElapsedMinutes(incident, nowUtc),
            incident.IsFirstResponseBreached,
            incident.IsResolutionBreached,
            historyDtos);
    }
}