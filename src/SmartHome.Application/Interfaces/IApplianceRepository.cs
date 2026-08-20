using SmartHome.Application.DTOs;
using SmartHome.Domain.Entities;

namespace SmartHome.Application.Interfaces;

public interface IApplianceRepository
{
    Task<IReadOnlyList<Appliance>> GetAllAsync(int? tenantId = null, CancellationToken cancellationToken = default);
    Task<Appliance?> GetByIdAsync(int id, int? tenantId = null, CancellationToken cancellationToken = default);
    Task<int> AddAsync(Appliance appliance, CancellationToken cancellationToken = default);
    Task UpdateAsync(Appliance appliance, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, int? tenantId = null, CancellationToken cancellationToken = default);
    Task<bool> ToggleAsync(int id, int? tenantId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetRoomsAsync(int? tenantId = null, CancellationToken cancellationToken = default);
    Task<DashboardStatsDto> GetStatsAsync(int? tenantId = null, CancellationToken cancellationToken = default);
    Task AddAuditLogAsync(ApplianceAuditLog log, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApplianceAuditLog>> GetAuditLogsAsync(int applianceId, int limit = 50, CancellationToken cancellationToken = default);
}
