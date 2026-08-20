using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;
using SmartHome.Domain.Entities;
using SmartHome.Domain.Enums;

namespace SmartHome.Infrastructure.Data;

public class SqlApplianceRepository : IApplianceRepository
{
    private readonly string _connectionString;
    private readonly ILogger<SqlApplianceRepository> _logger;

    public SqlApplianceRepository(string connectionString, ILogger<SqlApplianceRepository> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<IReadOnlyList<Appliance>> GetAllAsync(int? tenantId = null, CancellationToken cancellationToken = default)
    {
        var targetTenant = tenantId ?? 1;
        await using var connection = CreateConnection();
        const string sql = """
            SELECT a.Id, a.TenantId, a.Name, a.RoomId, r.Name AS RoomName, a.IsOn, a.PowerWatts, a.CreatedAt, a.UpdatedAt
            FROM dbo.Appliances a
            INNER JOIN dbo.Rooms r ON a.RoomId = r.Id
            WHERE a.TenantId = @TenantId
            ORDER BY a.Id ASC;
            """;

        var result = await connection.QueryAsync<Appliance>(
            new CommandDefinition(sql, new { TenantId = targetTenant }, cancellationToken: cancellationToken));
        return result.AsList();
    }

    public async Task<Appliance?> GetByIdAsync(int id, int? tenantId = null, CancellationToken cancellationToken = default)
    {
        var targetTenant = tenantId ?? 1;
        await using var connection = CreateConnection();
        const string sql = """
            SELECT a.Id, a.TenantId, a.Name, a.RoomId, r.Name AS RoomName, a.IsOn, a.PowerWatts, a.CreatedAt, a.UpdatedAt
            FROM dbo.Appliances a
            INNER JOIN dbo.Rooms r ON a.RoomId = r.Id
            WHERE a.Id = @Id AND a.TenantId = @TenantId;
            """;

        return await connection.QueryFirstOrDefaultAsync<Appliance>(
            new CommandDefinition(sql, new { Id = id, TenantId = targetTenant }, cancellationToken: cancellationToken));
    }

    public async Task<int> AddAsync(Appliance appliance, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            const string sql = """
                DECLARE @TargetRoomId INT = (SELECT Id FROM dbo.Rooms WHERE Name = @RoomName AND TenantId = @TenantId);
                IF @TargetRoomId IS NULL
                BEGIN
                    INSERT INTO dbo.Rooms (TenantId, Name) VALUES (@TenantId, @RoomName);
                    SET @TargetRoomId = CAST(SCOPE_IDENTITY() AS INT);
                END;

                INSERT INTO dbo.Appliances (TenantId, Name, RoomId, IsOn, PowerWatts, CreatedAt, UpdatedAt)
                VALUES (@TenantId, @Name, @TargetRoomId, @IsOn, @PowerWatts, SYSUTCDATETIME(), SYSUTCDATETIME());

                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            var id = await connection.ExecuteScalarAsync<int>(
                new CommandDefinition(
                    sql,
                    new { appliance.TenantId, appliance.Name, RoomName = appliance.RoomName, appliance.IsOn, appliance.PowerWatts },
                    transaction: transaction,
                    cancellationToken: cancellationToken));

            await transaction.CommitAsync(cancellationToken);
            return id;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task UpdateAsync(Appliance appliance, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            const string sql = """
                DECLARE @TargetRoomId INT = (SELECT Id FROM dbo.Rooms WHERE Name = @RoomName AND TenantId = @TenantId);
                IF @TargetRoomId IS NULL
                BEGIN
                    INSERT INTO dbo.Rooms (TenantId, Name) VALUES (@TenantId, @RoomName);
                    SET @TargetRoomId = CAST(SCOPE_IDENTITY() AS INT);
                END;

                UPDATE dbo.Appliances
                SET Name = @Name,
                    RoomId = @TargetRoomId,
                    IsOn = @IsOn,
                    PowerWatts = @PowerWatts,
                    UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND TenantId = @TenantId;
                """;

            await connection.ExecuteAsync(
                new CommandDefinition(
                    sql,
                    new { appliance.Id, appliance.TenantId, appliance.Name, RoomName = appliance.RoomName, appliance.IsOn, appliance.PowerWatts },
                    transaction: transaction,
                    cancellationToken: cancellationToken));

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task DeleteAsync(int id, int? tenantId = null, CancellationToken cancellationToken = default)
    {
        var targetTenant = tenantId ?? 1;
        await using var connection = CreateConnection();
        const string sql = "DELETE FROM dbo.Appliances WHERE Id = @Id AND TenantId = @TenantId;";
        await connection.ExecuteAsync(
            new CommandDefinition(sql, new { Id = id, TenantId = targetTenant }, cancellationToken: cancellationToken));
    }

    public async Task<bool> ToggleAsync(int id, int? tenantId = null, CancellationToken cancellationToken = default)
    {
        var targetTenant = tenantId ?? 1;
        await using var connection = CreateConnection();
        const string sql = """
            UPDATE dbo.Appliances
            SET IsOn = ~IsOn,
                UpdatedAt = SYSUTCDATETIME()
            OUTPUT inserted.IsOn
            WHERE Id = @Id AND TenantId = @TenantId;
            """;

        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(sql, new { Id = id, TenantId = targetTenant }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<string>> GetRoomsAsync(int? tenantId = null, CancellationToken cancellationToken = default)
    {
        var targetTenant = tenantId ?? 1;
        await using var connection = CreateConnection();
        const string sql = "SELECT Name FROM dbo.Rooms WHERE TenantId = @TenantId ORDER BY Name ASC;";
        var rooms = await connection.QueryAsync<string>(
            new CommandDefinition(sql, new { TenantId = targetTenant }, cancellationToken: cancellationToken));
        return rooms.AsList();
    }

    public async Task<DashboardStatsDto> GetStatsAsync(int? tenantId = null, CancellationToken cancellationToken = default)
    {
        var targetTenant = tenantId ?? 1;
        await using var connection = CreateConnection();
        const string appliancesSql = """
            SELECT a.Id, a.TenantId, a.Name, a.RoomId, r.Name AS RoomName, a.IsOn, a.PowerWatts, a.CreatedAt, a.UpdatedAt
            FROM dbo.Appliances a
            INNER JOIN dbo.Rooms r ON a.RoomId = r.Id
            WHERE a.TenantId = @TenantId;
            """;

        var appliances = (await connection.QueryAsync<Appliance>(
            new CommandDefinition(appliancesSql, new { TenantId = targetTenant }, cancellationToken: cancellationToken))).AsList();

        var total = appliances.Count;
        var active = appliances.Count(a => a.IsOn);
        var totalWatts = appliances.Where(a => a.IsOn).Sum(a => a.PowerWatts);

        var roomBreakdown = appliances
            .GroupBy(a => string.IsNullOrWhiteSpace(a.RoomName) ? "General" : a.RoomName)
            .Select(g => new RoomPowerDto(
                g.Key,
                g.Where(a => a.IsOn).Sum(a => a.PowerWatts),
                g.Count(a => a.IsOn),
                g.Count()
            ))
            .OrderByDescending(r => r.TotalWatts)
            .ToList();

        return new DashboardStatsDto(total, active, totalWatts, roomBreakdown);
    }

    public async Task AddAuditLogAsync(ApplianceAuditLog log, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = CreateConnection();
            const string sql = """
                INSERT INTO dbo.ApplianceAuditLog (TenantId, ApplianceId, Action, ChangedAt, Details)
                VALUES (@TenantId, @ApplianceId, @Action, @ChangedAt, @Details);
                """;

            await connection.ExecuteAsync(
                new CommandDefinition(
                    sql,
                    new { log.TenantId, log.ApplianceId, Action = log.Action.ToString(), log.ChangedAt, log.Details },
                    cancellationToken: cancellationToken));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to write audit log for Appliance ID {ApplianceId}.", log.ApplianceId);
        }
    }

    public async Task<IReadOnlyList<ApplianceAuditLog>> GetAuditLogsAsync(int applianceId, int limit = 50, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        const string sql = """
            SELECT TOP (@Limit) Id, TenantId, ApplianceId, Action, ChangedAt, Details
            FROM dbo.ApplianceAuditLog
            WHERE ApplianceId = @ApplianceId
            ORDER BY ChangedAt DESC;
            """;

        var rawList = await connection.QueryAsync(
            new CommandDefinition(sql, new { ApplianceId = applianceId, Limit = limit }, cancellationToken: cancellationToken));

        return rawList.Select(r => new ApplianceAuditLog
        {
            Id = (int)r.Id,
            TenantId = (int)(r.TenantId ?? 1),
            ApplianceId = (int)r.ApplianceId,
            Action = Enum.TryParse<AuditAction>((string)r.Action, out var parsed) ? parsed : AuditAction.Updated,
            ChangedAt = (DateTime)r.ChangedAt,
            Details = (string?)r.Details
        }).ToList();
    }
}
