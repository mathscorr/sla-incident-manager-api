using System.ComponentModel.DataAnnotations;
using SlaIncidentManager.Api.Domain.Enums;

namespace SlaIncidentManager.Api.Application.DTOs;

public record CreateIncidentDto(
    [Required(ErrorMessage = "O campo Title é obrigatório.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "O campo Title deve ter entre 3 e 150 caracteres.")]
    string Title,

    [Required(ErrorMessage = "O campo Description é obrigatório.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "O campo Description deve ter entre 5 e 1000 caracteres.")]
    string Description,

    [Required(ErrorMessage = "O campo SystemName é obrigatório.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "O campo SystemName deve ter entre 2 e 100 caracteres.")]
    string SystemName,

    [Required(ErrorMessage = "O campo Severity é obrigatório.")]
    [EnumDataType(typeof(IncidentSeverity), ErrorMessage = "Severidade inválida.")]
    IncidentSeverity Severity
);

public record StartIncidentDto(
    [StringLength(500, ErrorMessage = "O campo Note deve ter no máximo 500 caracteres.")]
    string? Note = null,

    [StringLength(100, ErrorMessage = "O campo ChangedBy deve ter no máximo 100 caracteres.")]
    string? ChangedBy = null
);

public record PauseIncidentDto(
    [StringLength(500, ErrorMessage = "O campo Note deve ter no máximo 500 caracteres.")]
    string? Note = null,

    [StringLength(100, ErrorMessage = "O campo ChangedBy deve ter no máximo 100 caracteres.")]
    string? ChangedBy = null
);

public record ResumeIncidentDto(
    [StringLength(500, ErrorMessage = "O campo Note deve ter no máximo 500 caracteres.")]
    string? Note = null,

    [StringLength(100, ErrorMessage = "O campo ChangedBy deve ter no máximo 100 caracteres.")]
    string? ChangedBy = null
);

public record ResolveIncidentDto(
    [StringLength(500, ErrorMessage = "O campo Note deve ter no máximo 500 caracteres.")]
    string? Note = null,

    [StringLength(100, ErrorMessage = "O campo ChangedBy deve ter no máximo 100 caracteres.")]
    string? ChangedBy = null
);

public record CloseIncidentDto(
    [StringLength(500, ErrorMessage = "O campo Note deve ter no máximo 500 caracteres.")]
    string? Note = null,

    [StringLength(100, ErrorMessage = "O campo ChangedBy deve ter no máximo 100 caracteres.")]
    string? ChangedBy = null
);

public record IncidentHistoryDto(
    int Id,
    IncidentStatus? PreviousStatus,
    IncidentStatus NewStatus,
    string Note,
    string ChangedBy,
    DateTime ChangedAtUtc
);

public record IncidentResponseDto(
    int Id,
    string Title,
    string Description,
    string SystemName,
    IncidentSeverity Severity,
    IncidentStatus Status,
    DateTime CreatedAtUtc,
    DateTime FirstResponseDueUtc,
    DateTime ResolutionDueUtc,
    DateTime? FirstRespondedAtUtc,
    DateTime? ResolvedAtUtc,
    DateTime? PausedAtUtc,
    int TotalPausedMinutes,
    int ActiveElapsedMinutes,
    bool IsFirstResponseBreached,
    bool IsResolutionBreached,
    IReadOnlyList<IncidentHistoryDto> History
);