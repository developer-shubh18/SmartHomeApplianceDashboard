using ApplianceDashboard.Models;

namespace ApplianceDashboard.Repositories;

/// <summary>
/// In-memory implementation — used in development / when no DB is configured.
/// Swapped out at startup via DI without changing any other code.
/// </summary>
public sealed class InMemoryApplianceRepository : IApplianceRepository
{
    private readonly List<Appliance> _store =
    [
        new() { Id = 1, Name = "Smart TV",        Room = "Living Room", IsOn = true,  PowerWatts = 120  },
        new() { Id = 2, Name = "Air Conditioner",  Room = "Bedroom",     IsOn = false, PowerWatts = 1500 },
        new() { Id = 3, Name = "Refrigerator",     Room = "Kitchen",     IsOn = true,  PowerWatts = 200  },
        new() { Id = 4, Name = "Washing Machine",  Room = "Laundry",     IsOn = false, PowerWatts = 500  },
    ];
    private int _nextId = 5;

    public IEnumerable<Appliance> GetAll() => _store.AsReadOnly();

    public Appliance? GetById(int id) => _store.FirstOrDefault(a => a.Id == id);

    public int Add(Appliance a)
    {
        a.Id = _nextId++;
        _store.Add(a);
        return a.Id;
    }

    public void Update(Appliance a)
    {
        var existing = GetById(a.Id);
        if (existing is null) return;
        existing.Name = a.Name; existing.Room = a.Room;
        existing.IsOn = a.IsOn; existing.PowerWatts = a.PowerWatts;
    }

    public void Delete(int id) => _store.RemoveAll(a => a.Id == id);

    public void Toggle(int id)
    {
        var a = GetById(id);
        if (a is not null) a.IsOn = !a.IsOn;
    }

    public IEnumerable<string> GetRooms() => _store.Select(a => a.Room).Distinct().OrderBy(r => r);
}
