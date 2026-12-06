using SlaIncidentManager.Api.Domain.Enums;

namespace SlaIncidentManager.Api.Domain.Entities;

public class IncidentHistory
{
    public int Id { get; set; }
    public int IncidentId { get; set; }
    public Incident Incident { get; set; } = null!;

    public IncidentStatus? PreviousStatus { get; set; }
    public IncidentStatus NewStatus { get; set; }
    public string Note { get; set; } = string.Empty;
    public string ChangedBy { get; set; } = "System";
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
}