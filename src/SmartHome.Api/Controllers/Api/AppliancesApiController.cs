using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;

namespace SmartHome.Api.Controllers.Api;

/// <summary>
/// REST API for Smart Home Appliances management, telemetry stats, and remote state toggling.
/// Base Route: /api/appliances
/// </summary>
[ApiController]
[Route("api/appliances")]
[Produces("application/json")]
public class AppliancesApiController : ControllerBase
{
    private readonly IApplianceService _service;

    public AppliancesApiController(IApplianceService service)
    {
        _service = service;
    }

    /// <summary>
    /// Retrieves all appliances with current status and power usage (scoped to user tenant).
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<ApplianceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var appliances = await _service.GetAllAsync(cancellationToken);
        return Ok(appliances);
    }

    /// <summary>
    /// Retrieves aggregate dashboard telemetry statistics (active counts, total watts, room breakdown).
    /// </summary>
    [HttpGet("stats")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(DashboardStatsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
    {
        var stats = await _service.GetStatsAsync(cancellationToken);
        return Ok(stats);
    }

    /// <summary>
    /// Retrieves a single appliance by its unique ID.
    /// </summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApplianceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var appliance = await _service.GetByIdAsync(id, cancellationToken);
        return Ok(appliance);
    }

    /// <summary>
    /// Creates a new smart home appliance.
    /// Permissions: Admin, HomeOwner
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,HomeOwner")]
    [ProducesResponseType(typeof(ApplianceDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] CreateApplianceDto dto, CancellationToken cancellationToken)
    {
        var created = await _service.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Updates an existing appliance.
    /// Permissions: Admin, HomeOwner
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,HomeOwner")]
    [ProducesResponseType(typeof(ApplianceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateApplianceDto dto, CancellationToken cancellationToken)
    {
        var updated = await _service.UpdateAsync(id, dto, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Deletes an appliance by ID.
    /// Permissions: Admin only
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Toggles the ON/OFF state of an appliance.
    /// Permissions: Admin, HomeOwner
    /// </summary>
    [HttpPatch("{id:int}/toggle")]
    [Authorize(Roles = "Admin,HomeOwner")]
    [ProducesResponseType(typeof(ApplianceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Toggle(int id, CancellationToken cancellationToken)
    {
        var toggled = await _service.ToggleAsync(id, cancellationToken);
        return Ok(toggled);
    }
}
