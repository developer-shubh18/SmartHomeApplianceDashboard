using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartHome.Application.Interfaces;
using SmartHome.Infrastructure.Data;
using SmartHome.Infrastructure.IoT.Mqtt;
using SmartHome.Infrastructure.IoT.Simulator;
using SmartHome.Infrastructure.Migrations;
using SmartHome.Infrastructure.Security;
using SmartHome.Infrastructure.Services;

namespace SmartHome.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("ApplianceDb");

        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddSingleton(sp =>
            {
                var logger = sp.GetRequiredService<ILogger<SqlDatabaseMigrator>>();
                return new SqlDatabaseMigrator(connectionString, logger);
            });

            services.AddScoped<IApplianceRepository>(sp =>
            {
                var logger = sp.GetRequiredService<ILogger<SqlApplianceRepository>>();
                return new SqlApplianceRepository(connectionString, logger);
            });
        }
        else
        {
            // Register singleton InMemory repository so state is preserved across web requests in dev mode
            services.AddSingleton<IApplianceRepository, InMemoryApplianceRepository>();
        }

        // Security & Authentication Services
        services.AddHttpContextAccessor();
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddScoped<ICurrentUserContext, CurrentUserContext>();
        services.AddScoped<IAuthService, AuthService>();

        // MQTT Configuration & Ingestion Worker
        services.Configure<MqttOptions>(configuration.GetSection(MqttOptions.SectionName));
        services.AddHostedService<MqttIngestionWorker>();

        // IoT Device Telemetry Simulator
        services.AddSingleton<SimulatorManager>();
        services.AddHostedService<DeviceSimulatorWorker>();

        return services;
    }
}
