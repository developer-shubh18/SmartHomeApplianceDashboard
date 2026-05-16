using ApplianceDashboard.Models;
using ApplianceDashboard.Repositories;

namespace ApplianceDashboard.Services;

/// <summary>
/// Business-logic layer. Depends on the repository abstraction, not a concrete class.
/// Keeps controllers thin and data access swappable (ADO.NET ↔ EF Core ↔ mock).
/// </summary>
public class ApplianceService(IApplianceRepository repo)
{
    public IEnumerable<Appliance> GetAll()      => repo.GetAll();
    public Appliance? GetById(int id)           => repo.GetById(id);
    public int  Add(Appliance a)                => repo.Add(a);
    public void Update(Appliance a)             => repo.Update(a);
    public void Delete(int id)                  => repo.Delete(id);
    public void Toggle(int id)                  => repo.Toggle(id);
    public IEnumerable<string> GetRooms()       => repo.GetRooms();

    public DashboardStats GetStats()
    {
        var all = repo.GetAll().ToList();
        return new DashboardStats(
            all.Count,
            all.Count(a => a.IsOn),
            all.Where(a => a.IsOn).Sum(a => a.PowerWatts),
            all.GroupBy(a => a.Room)
               .Select(g => new RoomPower(g.Key, g.Where(a => a.IsOn).Sum(a => a.PowerWatts)))
               .OrderByDescending(r => r.Watts)
               .ToList()
        );
    }
}

public record DashboardStats(int Total, int ActiveCount, int TotalWatts, List<RoomPower> ByRoom);
public record RoomPower(string Room, int Watts);
