using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;

namespace SmartHome.Api.Controllers.Api;

/// <summary>
/// REST API for monitoring detected electrical anomalies, power spikes, and phantom loads.
/// Base Route: /api/anomalies
/// </summary>
[ApiController]
[Route("api/anomalies")]
[Produces("application/json")]
public class AnomaliesApiController : ControllerBase
{
    private readonly IAnomalyService _anomalyService;

    public AnomaliesApiController(IAnomalyService anomalyService)
    {
        _anomalyService = anomalyService;
    }

    /// <summary>
    /// Retrieves all detected appliance anomalies (overloads, spikes, phantom power).
    /// Optional filter: '?isResolved=false'.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<AnomalyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAnomalies([FromQuery] bool? isResolved, CancellationToken cancellationToken)
    {
        var anomalies = await _anomalyService.GetAnomaliesAsync(isResolved, cancellationToken);
        return Ok(anomalies);
    }

    /// <summary>
    /// Resolves/acknowledges a detected electrical anomaly.
    /// Permissions: Admin, HomeOwner
    /// </summary>
    [HttpPatch("{id:int}/resolve")]
    [Authorize(Roles = "Admin,HomeOwner")]
    [ProducesResponseType(typeof(AnomalyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResolveAnomaly(
        int id,
        [FromBody] ResolveAnomalyRequestDto? request,
        CancellationToken cancellationToken)
    {
        var resolved = await _anomalyService.ResolveAnomalyAsync(id, request?.ResolutionNote, cancellationToken);
        return Ok(resolved);
    }
}
