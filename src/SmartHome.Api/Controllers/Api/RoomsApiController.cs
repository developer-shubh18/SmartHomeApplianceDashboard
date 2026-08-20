using Microsoft.AspNetCore.Mvc;
using SmartHome.Application.Interfaces;

namespace SmartHome.Api.Controllers.Api;

/// <summary>
/// REST API for Room management and lookup.
/// Base Route: /api/rooms
/// </summary>
[ApiController]
[Route("api/rooms")]
[Produces("application/json")]
public class RoomsApiController : ControllerBase
{
    private readonly IApplianceService _service;

    public RoomsApiController(IApplianceService service)
    {
        _service = service;
    }

    /// <summary>
    /// Retrieves all configured rooms.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var rooms = await _service.GetRoomsAsync(cancellationToken);
        return Ok(rooms);
    }
}
