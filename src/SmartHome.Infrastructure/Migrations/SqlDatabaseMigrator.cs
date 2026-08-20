using System.Reflection;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace SmartHome.Infrastructure.Migrations;

public class SqlDatabaseMigrator
{
    private readonly string _connectionString;
    private readonly ILogger<SqlDatabaseMigrator> _logger;

    public SqlDatabaseMigrator(string connectionString, ILogger<SqlDatabaseMigrator> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            _logger.LogInformation("Connected to SQL Server. Initializing migration schema...");

            // Ensure Migration History table exists
            const string createHistorySql = """
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = '__SchemaMigrations' AND schema_id = SCHEMA_ID('dbo'))
                BEGIN
                    CREATE TABLE dbo.__SchemaMigrations (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        ScriptName NVARCHAR(255) NOT NULL UNIQUE,
                        AppliedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
                    );
                END;
                """;
            await connection.ExecuteAsync(new CommandDefinition(createHistorySql, cancellationToken: cancellationToken));

            var appliedScripts = (await connection.QueryAsync<string>(
                new CommandDefinition("SELECT ScriptName FROM dbo.__SchemaMigrations", cancellationToken: cancellationToken)
            )).ToHashSet(StringComparer.OrdinalIgnoreCase);

            var assembly = typeof(SqlDatabaseMigrator).Assembly;
            var resourceNames = assembly.GetManifestResourceNames()
                .Where(r => r.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
                .OrderBy(r => r)
                .ToList();

            foreach (var resource in resourceNames)
            {
                var scriptName = resource.Split('.').TakeLast(2).Aggregate((a, b) => $"{a}.{b}");
                if (appliedScripts.Contains(scriptName))
                {
                    continue;
                }

                _logger.LogInformation("Applying database migration script: {ScriptName}...", scriptName);

                await using var stream = assembly.GetManifestResourceStream(resource);
                if (stream is null) continue;
                using var reader = new StreamReader(stream);
                var scriptSql = await reader.ReadToEndAsync(cancellationToken);

                await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
                try
                {
                    await connection.ExecuteAsync(new CommandDefinition(scriptSql, transaction: transaction, cancellationToken: cancellationToken));

                    const string insertHistorySql = "INSERT INTO dbo.__SchemaMigrations (ScriptName) VALUES (@ScriptName);";
                    await connection.ExecuteAsync(new CommandDefinition(insertHistorySql, new { ScriptName = scriptName }, transaction: transaction, cancellationToken: cancellationToken));

                    await transaction.CommitAsync(cancellationToken);
                    _logger.LogInformation("Migration {ScriptName} applied successfully.", scriptName);
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    _logger.LogError(ex, "Failed to apply migration {ScriptName}.", scriptName);
                    throw;
                }
            }

            _logger.LogInformation("All SQL database migrations are up to date.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while running database migrations on SQL Server.");
            throw;
        }
    }
}
