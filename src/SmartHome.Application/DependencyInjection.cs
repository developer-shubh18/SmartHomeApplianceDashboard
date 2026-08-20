using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;
using SmartHome.Application.Services;
using SmartHome.Application.Validators;

namespace SmartHome.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IValidator<CreateApplianceDto>, CreateApplianceValidator>();
        services.AddScoped<IValidator<UpdateApplianceDto>, UpdateApplianceValidator>();

        services.AddScoped<IApplianceService, ApplianceService>();
        services.AddScoped<ITelemetryService, TelemetryService>();

        return services;
    }
}
