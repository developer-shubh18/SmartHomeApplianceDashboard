using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;

namespace SmartHome.Api.Controllers.Api;

/// <summary>
/// REST API for AI-driven energy load and cost forecasting.
/// Base Route: /api/forecast
/// </summary>
[ApiController]
[Route("api/forecast")]
[Produces("application/json")]
public class ForecastApiController : ControllerBase
{
    private readonly IForecastService _forecastService;

    public ForecastApiController(IForecastService forecastService)
    {
        _forecastService = forecastService;
    }

    /// <summary>
    /// Generates a predictive 24-hour hourly energy consumption and cost forecast.
    /// </summary>
    [HttpGet("energy")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(EnergyForecastDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEnergyForecast(CancellationToken cancellationToken)
    {
        var forecast = await _forecastService.Generate24HourEnergyForecastAsync(cancellationToken);
        return Ok(forecast);
    }
}
