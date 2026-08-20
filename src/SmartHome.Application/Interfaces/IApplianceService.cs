using SmartHome.Application.DTOs;

namespace SmartHome.Application.Interfaces;

public interface IApplianceService
{
    Task<IReadOnlyList<ApplianceDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApplianceDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApplianceDto> CreateAsync(CreateApplianceDto dto, CancellationToken cancellationToken = default);
    Task<ApplianceDto> UpdateAsync(int id, UpdateApplianceDto dto, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<ApplianceDto> ToggleAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetRoomsAsync(CancellationToken cancellationToken = default);
    Task<DashboardStatsDto> GetStatsAsync(CancellationToken cancellationToken = default);
}
