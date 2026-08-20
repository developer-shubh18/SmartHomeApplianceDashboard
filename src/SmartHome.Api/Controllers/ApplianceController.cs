using Microsoft.AspNetCore.Mvc;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;

namespace SmartHome.Api.Controllers;

public class ApplianceController : Controller
{
    private readonly IApplianceService _service;

    public ApplianceController(IApplianceService service)
    {
        _service = service;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var stats = await _service.GetStatsAsync(cancellationToken);
        ViewBag.Stats = stats;
        var appliances = await _service.GetAllAsync(cancellationToken);
        return View(appliances);
    }

    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        ViewBag.Rooms = await _service.GetRoomsAsync(cancellationToken);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateApplianceDto appliance, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Rooms = await _service.GetRoomsAsync(cancellationToken);
            return View(appliance);
        }

        try
        {
            await _service.CreateAsync(appliance, cancellationToken);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Rooms = await _service.GetRoomsAsync(cancellationToken);
            return View(appliance);
        }
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        try
        {
            var appliance = await _service.GetByIdAsync(id, cancellationToken);
            ViewBag.Rooms = await _service.GetRoomsAsync(cancellationToken);
            var updateDto = new UpdateApplianceDto(appliance.Id, appliance.Name, appliance.Room, appliance.IsOn, appliance.PowerWatts);
            return View(updateDto);
        }
        catch
        {
            return NotFound();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateApplianceDto appliance, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Rooms = await _service.GetRoomsAsync(cancellationToken);
            return View(appliance);
        }

        try
        {
            await _service.UpdateAsync(id, appliance, cancellationToken);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Rooms = await _service.GetRoomsAsync(cancellationToken);
            return View(appliance);
        }
    }

    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            var appliance = await _service.GetByIdAsync(id, cancellationToken);
            return View(appliance);
        }
        catch
        {
            return NotFound();
        }
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(id, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id, CancellationToken cancellationToken)
    {
        await _service.ToggleAsync(id, cancellationToken);
        return RedirectToAction(nameof(Index));
    }
}
