using ApplianceDashboard.Models;
using ApplianceDashboard.Services;
using Microsoft.AspNetCore.Mvc;

namespace ApplianceDashboard.Api;

/// <summary>
/// REST Web API — exposes appliance data as JSON for JavaScript / external clients.
/// Route: /api/appliances
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AppliancesApiController(ApplianceService service) : ControllerBase
{
    // GET /api/appliances
    [HttpGet]
    public IActionResult GetAll() => Ok(service.GetAll());

    // GET /api/appliances/stats
    [HttpGet("stats")]
    public IActionResult GetStats() => Ok(service.GetStats());

    // GET /api/appliances/{id}
    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var appliance = service.GetById(id);
        return appliance is null ? NotFound() : Ok(appliance);
    }

    // POST /api/appliances
    [HttpPost]
    public IActionResult Create([FromBody] Appliance appliance)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var id = service.Add(appliance);
        return CreatedAtAction(nameof(GetById), new { id }, service.GetById(id));
    }

    // PUT /api/appliances/{id}
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] Appliance appliance)
    {
        if (id != appliance.Id) return BadRequest("ID mismatch");
        if (service.GetById(id) is null) return NotFound();
        if (!ModelState.IsValid) return BadRequest(ModelState);
        service.Update(appliance);
        return NoContent();
    }

    // DELETE /api/appliances/{id}
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        if (service.GetById(id) is null) return NotFound();
        service.Delete(id);
        return NoContent();
    }

    // PATCH /api/appliances/{id}/toggle
    [HttpPatch("{id:int}/toggle")]
    public IActionResult Toggle(int id)
    {
        if (service.GetById(id) is null) return NotFound();
        service.Toggle(id);
        return Ok(service.GetById(id));
    }
}
