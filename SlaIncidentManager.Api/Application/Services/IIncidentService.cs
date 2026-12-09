using SlaIncidentManager.Api.Application.DTOs;
using SlaIncidentManager.Api.Domain.Enums;

namespace SlaIncidentManager.Api.Application.Services;

public interface IIncidentService
{
    Task<IncidentResponseDto> CreateAsync(CreateIncidentDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IncidentResponseDto>> GetAllAsync(IncidentStatus? status = null, IncidentSeverity? severity = null, CancellationToken cancellationToken = default);
    Task<IncidentResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IncidentResponseDto> StartAsync(int id, StartIncidentDto? dto = null, CancellationToken cancellationToken = default);
    Task<IncidentResponseDto> PauseAsync(int id, PauseIncidentDto? dto = null, CancellationToken cancellationToken = default);
    Task<IncidentResponseDto> ResumeAsync(int id, ResumeIncidentDto? dto = null, CancellationToken cancellationToken = default);
    Task<IncidentResponseDto> ResolveAsync(int id, ResolveIncidentDto? dto = null, CancellationToken cancellationToken = default);
    Task<IncidentResponseDto> CloseAsync(int id, CloseIncidentDto? dto = null, CancellationToken cancellationToken = default);
}