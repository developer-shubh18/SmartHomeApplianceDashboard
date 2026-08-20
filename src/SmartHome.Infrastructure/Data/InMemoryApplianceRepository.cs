using System.Collections.Concurrent;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;
using SmartHome.Domain.Entities;

namespace SmartHome.Infrastructure.Data;

public class InMemoryApplianceRepository : IApplianceRepository
{
    private readonly ConcurrentDictionary<int, Appliance> _appliances = new();
    private readonly ConcurrentBag<ApplianceAuditLog> _auditLogs = new();
    private int _nextId = 0;

    public InMemoryApplianceRepository()
    {
        SeedDefaultAppliances();
    }

    private void SeedDefaultAppliances()
    {
        // Tenant 1 (Primary Home)
        var tenant1List = new (string Name, string Room, bool IsOn, int Watts)[]
        {
            ("Smart OLED TV 65\"",        "Living Room", true,  140),
            ("Living Room Soundbar",     "Living Room", true,  45),
            ("Inverter Air Conditioner", "Bedroom",     false, 1200),
            ("Smart Refrigerator",       "Kitchen",     true,  180),
            ("Induction Cooktop",        "Kitchen",     false, 2200),
            ("Washing Machine Front",    "Laundry",     false, 500),
            ("Workstation PC",           "Home Office", true,  350)
        };

        foreach (var item in tenant1List)
        {
            var id = Interlocked.Increment(ref _nextId);
            _appliances[id] = new Appliance
            {
                Id = id,
                TenantId = 1,
                Name = item.Name,
                RoomName = item.Room,
                IsOn = item.IsOn,
                PowerWatts = item.Watts,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        // Tenant 2 (Demo Guest Home)
        var tenant2List = new (string Name, string Room, bool IsOn, int Watts)[]
        {
            ("Studio Smart TV", "Main Room", true, 90),
            ("Mini Fridge",     "Kitchenette", true, 75),
            ("Studio AC Unit",  "Main Room", false, 950)
        };

        foreach (var item in tenant2List)
        {
            var id = Interlocked.Increment(ref _nextId);
            _appliances[id] = new Appliance
            {
                Id = id,
                TenantId = 2,
                Name = item.Name,
                RoomName = item.Room,
                IsOn = item.IsOn,
                PowerWatts = item.Watts,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }
    }

    public Task<IReadOnlyList<Appliance>> GetAllAsync(int? tenantId = null, CancellationToken cancellationToken = default)
    {
        var targetTenant = tenantId ?? 1;
        IReadOnlyList<Appliance> list = _appliances.Values
            .Where(a => a.TenantId == targetTenant)
            .OrderBy(a => a.Id)
            .ToList();

        return Task.FromResult(list);
    }

    public Task<Appliance?> GetByIdAsync(int id, int? tenantId = null, CancellationToken cancellationToken = default)
    {
        _appliances.TryGetValue(id, out var appliance);
        if (appliance != null && tenantId.HasValue && appliance.TenantId != tenantId.Value)
        {
            return Task.FromResult<Appliance?>(null);
        }
        return Task.FromResult(appliance);
    }

    public Task<int> AddAsync(Appliance appliance, CancellationToken cancellationToken = default)
    {
        var id = Interlocked.Increment(ref _nextId);
        appliance.Id = id;
        appliance.CreatedAt = DateTime.UtcNow;
        appliance.UpdatedAt = DateTime.UtcNow;
        _appliances[id] = appliance;
        return Task.FromResult(id);
    }

    public Task UpdateAsync(Appliance appliance, CancellationToken cancellationToken = default)
    {
        if (_appliances.ContainsKey(appliance.Id))
        {
            appliance.UpdatedAt = DateTime.UtcNow;
            _appliances[appliance.Id] = appliance;
        }
        return Task.CompletedTask;
    }

    public Task DeleteAsync(int id, int? tenantId = null, CancellationToken cancellationToken = default)
    {
        if (_appliances.TryGetValue(id, out var existing))
        {
            if (!tenantId.HasValue || existing.TenantId == tenantId.Value)
            {
                _appliances.TryRemove(id, out _);
            }
        }
        return Task.CompletedTask;
    }

    public Task<bool> ToggleAsync(int id, int? tenantId = null, CancellationToken cancellationToken = default)
    {
        if (_appliances.TryGetValue(id, out var appliance))
        {
            if (!tenantId.HasValue || appliance.TenantId == tenantId.Value)
            {
                appliance.Toggle();
                return Task.FromResult(appliance.IsOn);
            }
        }
        return Task.FromResult(false);
    }

    public Task<IReadOnlyList<string>> GetRoomsAsync(int? tenantId = null, CancellationToken cancellationToken = default)
    {
        var targetTenant = tenantId ?? 1;
        IReadOnlyList<string> rooms = _appliances.Values
            .Where(a => a.TenantId == targetTenant)
            .Select(a => a.RoomName)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(r => r)
            .ToList();

        return Task.FromResult(rooms);
    }

    public Task<DashboardStatsDto> GetStatsAsync(int? tenantId = null, CancellationToken cancellationToken = default)
    {
        var targetTenant = tenantId ?? 1;
        var all = _appliances.Values.Where(a => a.TenantId == targetTenant).ToList();
        var total = all.Count;
        var active = all.Count(a => a.IsOn);
        var totalWatts = all.Where(a => a.IsOn).Sum(a => a.PowerWatts);

        var roomBreakdown = all
            .GroupBy(a => string.IsNullOrWhiteSpace(a.RoomName) ? "General" : a.RoomName)
            .Select(g => new RoomPowerDto(
                g.Key,
                g.Where(a => a.IsOn).Sum(a => a.PowerWatts),
                g.Count(a => a.IsOn),
                g.Count()
            ))
            .OrderByDescending(r => r.TotalWatts)
            .ToList();

        return Task.FromResult(new DashboardStatsDto(total, active, totalWatts, roomBreakdown));
    }

    public Task AddAuditLogAsync(ApplianceAuditLog log, CancellationToken cancellationToken = default)
    {
        _auditLogs.Add(log);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ApplianceAuditLog>> GetAuditLogsAsync(int applianceId, int limit = 50, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ApplianceAuditLog> logs = _auditLogs
            .Where(l => l.ApplianceId == applianceId)
            .OrderByDescending(l => l.ChangedAt)
            .Take(limit)
            .ToList();

        return Task.FromResult(logs);
    }
}
