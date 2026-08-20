using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;

namespace SmartHome.Api.Controllers.Api;

/// <summary>
/// REST API for historical time-series telemetry data and energy analytics.
/// Base Route: /api/telemetry
/// </summary>
[ApiController]
[Route("api/telemetry")]
[Produces("application/json")]
public class TelemetryApiController : ControllerBase
{
    private readonly ITelemetryService _telemetryService;

    public TelemetryApiController(ITelemetryService telemetryService)
    {
        _telemetryService = telemetryService;
    }

    /// <summary>
    /// Retrieves historical power telemetry time-series points for a specific appliance.
    /// Time ranges supported: '1h', '24h' (default), '7d', '30d'.
    /// </summary>
    [HttpGet("history/{applianceId:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApplianceTelemetryHistoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistory(
        int applianceId,
        [FromQuery] string range = "24h",
        CancellationToken cancellationToken = default)
    {
        var history = await _telemetryService.GetApplianceHistoryAsync(applianceId, range, cancellationToken);
        return Ok(history);
    }

    /// <summary>
    /// Retrieves household aggregate energy analytics, kWh consumption, electricity cost estimations ($), and carbon footprint metrics.
    /// </summary>
    [HttpGet("analytics")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(EnergyAnalyticsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAnalytics(CancellationToken cancellationToken)
    {
        var analytics = await _telemetryService.GetHouseholdEnergyAnalyticsAsync(cancellationToken);
        return Ok(analytics);
    }
}
