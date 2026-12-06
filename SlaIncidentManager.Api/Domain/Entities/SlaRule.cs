using SlaIncidentManager.Api.Domain.Enums;

namespace SlaIncidentManager.Api.Domain.Entities;

public class SlaRule
{
    public int Id { get; set; }
    public IncidentSeverity Severity { get; set; }
    public int FirstResponseMinutes { get; set; }
    public int ResolutionMinutes { get; set; }
    public string Description { get; set; } = string.Empty;
}