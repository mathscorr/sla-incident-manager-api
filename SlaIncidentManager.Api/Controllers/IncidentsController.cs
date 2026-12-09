using Microsoft.AspNetCore.Mvc;
using SlaIncidentManager.Api.Application.DTOs;
using SlaIncidentManager.Api.Application.Services;
using SlaIncidentManager.Api.Domain.Enums;

namespace SlaIncidentManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IncidentsController : ControllerBase
{
    private readonly IIncidentService _incidentService;

    public IncidentsController(IIncidentService incidentService)
    {
        _incidentService = incidentService;
    }

    [HttpPost]
    public async Task<ActionResult<IncidentResponseDto>> Create(
        [FromBody] CreateIncidentDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _incidentService.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IncidentResponseDto>>> GetAll(
        [FromQuery] IncidentStatus? status,
        [FromQuery] IncidentSeverity? severity,
        CancellationToken cancellationToken)
    {
        var list = await _incidentService.GetAllAsync(status, severity, cancellationToken);
        return Ok(list);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<IncidentResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var incident = await _incidentService.GetByIdAsync(id, cancellationToken);
        return incident is null ? NotFound() : Ok(incident);
    }

    [HttpPost("{id:int}/start")]
    public async Task<ActionResult<IncidentResponseDto>> Start(
        int id,
        [FromBody] StartIncidentDto? dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _incidentService.StartAsync(id, dto, cancellationToken);
            return Ok(updated);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/pause")]
    public async Task<ActionResult<IncidentResponseDto>> Pause(
        int id,
        [FromBody] PauseIncidentDto? dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _incidentService.PauseAsync(id, dto, cancellationToken);
            return Ok(updated);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/resume")]
    public async Task<ActionResult<IncidentResponseDto>> Resume(
        int id,
        [FromBody] ResumeIncidentDto? dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _incidentService.ResumeAsync(id, dto, cancellationToken);
            return Ok(updated);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/resolve")]
    public async Task<ActionResult<IncidentResponseDto>> Resolve(
        int id,
        [FromBody] ResolveIncidentDto? dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _incidentService.ResolveAsync(id, dto, cancellationToken);
            return Ok(updated);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/close")]
    public async Task<ActionResult<IncidentResponseDto>> Close(
        int id,
        [FromBody] CloseIncidentDto? dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _incidentService.CloseAsync(id, dto, cancellationToken);
            return Ok(updated);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}