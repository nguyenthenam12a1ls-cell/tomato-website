using Microsoft.AspNetCore.Mvc;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Services.Interfaces;

namespace Tomato.Api.Controllers;

[ApiController]
public sealed class HealthController : ControllerBase
{
    private readonly IHealthDiagService _healthDiagService;

    public HealthController(IHealthDiagService healthDiagService)
    {
        _healthDiagService = healthDiagService;
    }

    [HttpGet("/")]
    [Produces("text/plain")]
    public IActionResult Root()
    {
        return Content("API Working", "text/plain");
    }

    [HttpGet("/api/health/db")]
    public async Task<IActionResult> DatabaseHealth(CancellationToken ct)
    {
        var result = await _healthDiagService.CheckDatabaseHealthAsync(ct);
        return Ok(ApiResponse<DatabaseHealthDto>.Ok(
            result.Connected ? "PostgreSQL connection healthy" : "PostgreSQL unavailable",
            result));
    }
}
