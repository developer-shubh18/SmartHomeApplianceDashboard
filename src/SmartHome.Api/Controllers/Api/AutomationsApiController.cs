using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;

namespace SmartHome.Api.Controllers.Api;

/// <summary>
/// REST API for configuring and triggering smart automation and overload protection rules.
/// Base Route: /api/automations
/// </summary>
[ApiController]
[Route("api/automations")]
[Produces("application/json")]
public class AutomationsApiController : ControllerBase
{
    private readonly IAutomationService _automationService;

    public AutomationsApiController(IAutomationService automationService)
    {
        _automationService = automationService;
    }

    /// <summary>
    /// Retrieves all configured automation and overload rules.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<AutomationRuleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRules(CancellationToken cancellationToken)
    {
        var rules = await _automationService.GetRulesAsync(cancellationToken);
        return Ok(rules);
    }

    /// <summary>
    /// Creates a new automation rule (e.g., auto turn off device when watts > 2500).
    /// Permissions: Admin, HomeOwner
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,HomeOwner")]
    [ProducesResponseType(typeof(AutomationRuleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateRule([FromBody] CreateAutomationRuleDto dto, CancellationToken cancellationToken)
    {
        var created = await _automationService.CreateRuleAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetRules), new { id = created.Id }, created);
    }

    /// <summary>
    /// Enables or disables an automation rule.
    /// Permissions: Admin, HomeOwner
    /// </summary>
    [HttpPatch("{id:int}/toggle")]
    [Authorize(Roles = "Admin,HomeOwner")]
    [ProducesResponseType(typeof(AutomationRuleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleRule(int id, CancellationToken cancellationToken)
    {
        var toggled = await _automationService.ToggleRuleAsync(id, cancellationToken);
        return Ok(toggled);
    }

    /// <summary>
    /// Deletes an automation rule.
    /// Permissions: Admin
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteRule(int id, CancellationToken cancellationToken)
    {
        await _automationService.DeleteRuleAsync(id, cancellationToken);
        return NoContent();
    }
}
