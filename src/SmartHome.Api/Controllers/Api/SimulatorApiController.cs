using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartHome.Application.DTOs;
using SmartHome.Infrastructure.IoT.Simulator;

namespace SmartHome.Api.Controllers.Api;

/// <summary>
/// REST API for controlling and monitoring the IoT Device Telemetry Simulator.
/// Base Route: /api/simulator
/// </summary>
[ApiController]
[Route("api/simulator")]
[Produces("application/json")]
public class SimulatorApiController : ControllerBase
{
    private readonly SimulatorManager _simulatorManager;

    public SimulatorApiController(SimulatorManager simulatorManager)
    {
        _simulatorManager = simulatorManager;
    }

    /// <summary>
    /// Gets the current running status and telemetry interval of the IoT simulator.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SimulatorStatusDto), StatusCodes.Status200OK)]
    public IActionResult GetStatus()
    {
        return Ok(_simulatorManager.GetStatus());
    }

    /// <summary>
    /// Starts the background IoT telemetry simulator.
    /// Permissions: Admin, HomeOwner
    /// </summary>
    [HttpPost("start")]
    [Authorize(Roles = "Admin,HomeOwner")]
    [ProducesResponseType(typeof(SimulatorStatusDto), StatusCodes.Status200OK)]
    public IActionResult Start([FromQuery] int? intervalMs)
    {
        _simulatorManager.IsRunning = true;
        if (intervalMs.HasValue)
        {
            _simulatorManager.IntervalMs = intervalMs.Value;
        }
        return Ok(_simulatorManager.GetStatus());
    }

    /// <summary>
    /// Stops the background IoT telemetry simulator.
    /// Permissions: Admin
    /// </summary>
    [HttpPost("stop")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(SimulatorStatusDto), StatusCodes.Status200OK)]
    public IActionResult Stop()
    {
        _simulatorManager.IsRunning = false;
        return Ok(_simulatorManager.GetStatus());
    }

    /// <summary>
    /// Updates the simulator configuration (enable/disable and tick interval).
    /// Permissions: Admin
    /// </summary>
    [HttpPost("configure")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(SimulatorStatusDto), StatusCodes.Status200OK)]
    public IActionResult Configure([FromBody] SimulatorControlRequest request)
    {
        _simulatorManager.IsRunning = request.Enable;
        if (request.IntervalMs.HasValue)
        {
            _simulatorManager.IntervalMs = request.IntervalMs.Value;
        }
        return Ok(_simulatorManager.GetStatus());
    }
}
