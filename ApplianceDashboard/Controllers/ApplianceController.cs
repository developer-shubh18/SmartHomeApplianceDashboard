using ApplianceDashboard.Models;
using ApplianceDashboard.Services;
using Microsoft.AspNetCore.Mvc;

namespace ApplianceDashboard.Controllers;

public class ApplianceController(ApplianceService service) : Controller
{
    public IActionResult Index()
    {
        ViewBag.Stats = service.GetStats();
        return View(service.GetAll().ToList());
    }

    public IActionResult Create()
    {
        ViewBag.Rooms = service.GetRooms();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(Appliance appliance)
    {
        if (!ModelState.IsValid) { ViewBag.Rooms = service.GetRooms(); return View(appliance); }
        service.Add(appliance);
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        var appliance = service.GetById(id);
        if (appliance is null) return NotFound();
        ViewBag.Rooms = service.GetRooms();
        return View(appliance);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(Appliance appliance)
    {
        if (!ModelState.IsValid) { ViewBag.Rooms = service.GetRooms(); return View(appliance); }
        service.Update(appliance);
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Delete(int id)
    {
        var appliance = service.GetById(id);
        return appliance is null ? NotFound() : View(appliance);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        service.Delete(id);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Toggle(int id)
    {
        service.Toggle(id);
        return RedirectToAction(nameof(Index));
    }
}
