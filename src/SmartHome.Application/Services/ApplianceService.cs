using FluentValidation;
using Microsoft.Extensions.Logging;
using SmartHome.Application.DTOs;
using SmartHome.Application.Exceptions;
using SmartHome.Application.Interfaces;
using SmartHome.Domain.Entities;
using SmartHome.Domain.Enums;
using ValidationException = SmartHome.Application.Exceptions.ValidationException;

namespace SmartHome.Application.Services;

public class ApplianceService : IApplianceService
{
    private readonly IApplianceRepository _repository;
    private readonly IValidator<CreateApplianceDto> _createValidator;
    private readonly IValidator<UpdateApplianceDto> _updateValidator;
    private readonly IRealtimeNotifier _notifier;
    private readonly ICacheService? _cacheService;
    private readonly ICurrentUserContext? _currentUserContext;
    private readonly ILogger<ApplianceService> _logger;

    public ApplianceService(
        IApplianceRepository repository,
        IValidator<CreateApplianceDto> createValidator,
        IValidator<UpdateApplianceDto> updateValidator,
        IRealtimeNotifier notifier,
        ILogger<ApplianceService> logger,
        ICurrentUserContext? currentUserContext = null,
        ICacheService? cacheService = null)
    {
        _repository = repository;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _notifier = notifier;
        _logger = logger;
        _currentUserContext = currentUserContext;
        _cacheService = cacheService;
    }

    private int CurrentTenantId => _currentUserContext?.TenantId ?? 1;

    private async Task InvalidateStatsCacheAsync(CancellationToken cancellationToken)
    {
        if (_cacheService != null)
        {
            await _cacheService.RemoveAsync($"dashboard_stats_tenant_{CurrentTenantId}", cancellationToken);
            await _cacheService.RemoveAsync($"energy_analytics_tenant_{CurrentTenantId}", cancellationToken);
        }
    }

    public async Task<IReadOnlyList<ApplianceDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _repository.GetAllAsync(CurrentTenantId, cancellationToken);
        return entities.Select(MapToDto).ToList();
    }

    public async Task<ApplianceDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, CurrentTenantId, cancellationToken);
        if (entity is null)
        {
            _logger.LogWarning("Appliance with ID {ApplianceId} not found in tenant {TenantId}.", id, CurrentTenantId);
            throw new NotFoundException("Appliance", id);
        }

        return MapToDto(entity);
    }

    public async Task<ApplianceDto> CreateAsync(CreateApplianceDto dto, CancellationToken cancellationToken = default)
    {
        var validationResult = await _createValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.ToDictionary();
            throw new ValidationException(errors);
        }

        var appliance = new Appliance(dto.Name, dto.Room, dto.IsOn, dto.PowerWatts, tenantId: CurrentTenantId);
        var id = await _repository.AddAsync(appliance, cancellationToken);
        appliance.Id = id;

        await _repository.AddAuditLogAsync(
            new ApplianceAuditLog(id, AuditAction.Created, $"Appliance '{dto.Name}' created in room '{dto.Room}' with {dto.PowerWatts}W (State: {(dto.IsOn ? "ON" : "OFF")})", CurrentTenantId),
            cancellationToken);

        _logger.LogInformation("Created new appliance '{ApplianceName}' with ID {ApplianceId} in tenant {TenantId}.", appliance.Name, id, CurrentTenantId);
        var createdDto = MapToDto(appliance);

        // Invalidate cached stats
        await InvalidateStatsCacheAsync(cancellationToken);

        // Broadcast real-time creation and refreshed stats
        await _notifier.NotifyApplianceCreatedAsync(createdDto, cancellationToken);
        var stats = await _repository.GetStatsAsync(CurrentTenantId, cancellationToken);
        await _notifier.NotifyStatsChangedAsync(stats, cancellationToken);

        return createdDto;
    }

    public async Task<ApplianceDto> UpdateAsync(int id, UpdateApplianceDto dto, CancellationToken cancellationToken = default)
    {
        if (id != dto.Id)
        {
            throw new ValidationException("Id", "Route ID does not match the payload ID.");
        }

        var validationResult = await _updateValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.ToDictionary();
            throw new ValidationException(errors);
        }

        var existing = await _repository.GetByIdAsync(id, CurrentTenantId, cancellationToken);
        if (existing is null)
        {
            throw new NotFoundException("Appliance", id);
        }

        existing.UpdateDetails(dto.Name, dto.Room, dto.IsOn, dto.PowerWatts);
        await _repository.UpdateAsync(existing, cancellationToken);

        await _repository.AddAuditLogAsync(
            new ApplianceAuditLog(id, AuditAction.Updated, $"Updated appliance details for ID {id}.", CurrentTenantId),
            cancellationToken);

        _logger.LogInformation("Updated appliance ID {ApplianceId} in tenant {TenantId}.", id, CurrentTenantId);
        var updatedDto = MapToDto(existing);

        // Invalidate cached stats
        await InvalidateStatsCacheAsync(cancellationToken);

        // Broadcast real-time update and refreshed stats
        await _notifier.NotifyApplianceUpdatedAsync(updatedDto, cancellationToken);
        var stats = await _repository.GetStatsAsync(CurrentTenantId, cancellationToken);
        await _notifier.NotifyStatsChangedAsync(stats, cancellationToken);

        return updatedDto;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetByIdAsync(id, CurrentTenantId, cancellationToken);
        if (existing is null)
        {
            throw new NotFoundException("Appliance", id);
        }

        await _repository.AddAuditLogAsync(
            new ApplianceAuditLog(id, AuditAction.Deleted, $"Deleted appliance '{existing.Name}' (ID {id}).", CurrentTenantId),
            cancellationToken);

        await _repository.DeleteAsync(id, CurrentTenantId, cancellationToken);
        _logger.LogInformation("Deleted appliance ID {ApplianceId} from tenant {TenantId}.", id, CurrentTenantId);

        // Invalidate cached stats
        await InvalidateStatsCacheAsync(cancellationToken);

        // Broadcast real-time deletion and refreshed stats
        await _notifier.NotifyApplianceDeletedAsync(id, cancellationToken);
        var stats = await _repository.GetStatsAsync(CurrentTenantId, cancellationToken);
        await _notifier.NotifyStatsChangedAsync(stats, cancellationToken);
    }

    public async Task<ApplianceDto> ToggleAsync(int id, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetByIdAsync(id, CurrentTenantId, cancellationToken);
        if (existing is null)
        {
            throw new NotFoundException("Appliance", id);
        }

        await _repository.ToggleAsync(id, CurrentTenantId, cancellationToken);

        // Fetch refreshed state
        var updated = await _repository.GetByIdAsync(id, CurrentTenantId, cancellationToken) ?? existing;

        await _repository.AddAuditLogAsync(
            new ApplianceAuditLog(id, AuditAction.Toggled, $"Toggled appliance '{updated.Name}' state to {(updated.IsOn ? "ON" : "OFF")}.", CurrentTenantId),
            cancellationToken);

        _logger.LogInformation("Toggled appliance ID {ApplianceId} to {Status} in tenant {TenantId}.", id, updated.IsOn ? "ON" : "OFF", CurrentTenantId);
        var toggledDto = MapToDto(updated);

        // Invalidate cached stats
        await InvalidateStatsCacheAsync(cancellationToken);

        // Broadcast real-time toggle and refreshed stats
        await _notifier.NotifyApplianceToggledAsync(toggledDto, cancellationToken);
        var stats = await _repository.GetStatsAsync(CurrentTenantId, cancellationToken);
        await _notifier.NotifyStatsChangedAsync(stats, cancellationToken);

        return toggledDto;
    }

    public async Task<IReadOnlyList<string>> GetRoomsAsync(CancellationToken cancellationToken = default)
    {
        return await _repository.GetRoomsAsync(CurrentTenantId, cancellationToken);
    }

    public async Task<DashboardStatsDto> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var cacheKey = $"dashboard_stats_tenant_{CurrentTenantId}";
        if (_cacheService != null)
        {
            var cached = await _cacheService.GetAsync<DashboardStatsDto>(cacheKey, cancellationToken);
            if (cached != null)
            {
                return cached;
            }
        }

        var stats = await _repository.GetStatsAsync(CurrentTenantId, cancellationToken);

        if (_cacheService != null)
        {
            await _cacheService.SetAsync(cacheKey, stats, TimeSpan.FromSeconds(10), cancellationToken);
        }

        return stats;
    }

    private static ApplianceDto MapToDto(Appliance a) =>
        new(
            a.Id,
            a.Name,
            a.RoomId,
            string.IsNullOrWhiteSpace(a.RoomName) ? "General" : a.RoomName,
            a.IsOn,
            a.PowerWatts,
            a.CreatedAt,
            a.UpdatedAt
        );
}
