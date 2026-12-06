using SlaIncidentManager.Api.Domain.Enums;

namespace SlaIncidentManager.Api.Domain.Entities;

public class Incident
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string SystemName { get; set; } = string.Empty;
    public IncidentSeverity Severity { get; set; }
    public IncidentStatus Status { get; set; } = IncidentStatus.Open;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime FirstResponseDueUtc { get; set; }
    public DateTime ResolutionDueUtc { get; set; }

    public DateTime? FirstRespondedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public DateTime? PausedAtUtc { get; set; }
    public int TotalPausedMinutes { get; set; } = 0;

    public bool IsFirstResponseBreached =>
        FirstRespondedAtUtc.HasValue
            ? FirstRespondedAtUtc.Value > FirstResponseDueUtc
            : DateTime.UtcNow > FirstResponseDueUtc;

    public bool IsResolutionBreached =>
        ResolvedAtUtc.HasValue
            ? ResolvedAtUtc.Value > ResolutionDueUtc
            : Status != IncidentStatus.Paused && DateTime.UtcNow > ResolutionDueUtc;

    public ICollection<IncidentHistory> History { get; set; } = new List<IncidentHistory>();
}