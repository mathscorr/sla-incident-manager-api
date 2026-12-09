using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SlaIncidentManager.Api.Domain.Entities;
using SlaIncidentManager.Api.Infrastructure.Data;

namespace SlaIncidentManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SlaRulesController : ControllerBase
{
    private readonly AppDbContext _context;

    public SlaRulesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SlaRule>>> GetAll(CancellationToken cancellationToken)
    {
        var rules = await _context.SlaRules
            .AsNoTracking()
            .OrderBy(r => r.Severity)
            .ToListAsync(cancellationToken);

        return Ok(rules);
    }
}