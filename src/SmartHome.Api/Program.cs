using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SmartHome.Api.Hubs;
using SmartHome.Api.Middleware;
using SmartHome.Api.Services;
using SmartHome.Application;
using SmartHome.Application.Interfaces;
using SmartHome.Infrastructure;
using SmartHome.Infrastructure.Migrations;
using SmartHome.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

// ── 1. Services Configuration ───────────────────────────────────────────────
builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHealthChecks();
builder.Services.AddSignalR();

// Register Realtime Notifier bridging Application Layer to SignalR Hub
builder.Services.AddSingleton<IRealtimeNotifier, SignalRRealtimeNotifier>();

// Register Clean Architecture layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ── 2. Security: JWT Authentication & Authorization ────────────────────────
var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var secretKey = Encoding.UTF8.GetBytes(jwtOptions.SecretKey);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(secretKey),
        ValidateIssuer = true,
        ValidIssuer = jwtOptions.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtOptions.Audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("HomeOwnerOrAdmin", policy => policy.RequireRole("Admin", "HomeOwner"));
});

// ── 3. Security: Rate Limiting Middleware ──────────────────────────────────
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("fixed-api-limit", opt =>
    {
        opt.PermitLimit = 120;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 20;
    });
});

// ── 4. OpenAPI / Swagger with JWT Security Definition ──────────────────────
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Smart Home Appliance Enterprise API",
        Version = "v1",
        Description = "Production-grade RESTful API with JWT Authentication, Role-Based Access Control, and SignalR telemetry."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT Bearer token.\n\nExample Demo Tokens (generate via `/api/auth/login`):\n• Admin: admin@smarthome.io / Admin@123\n• HomeOwner: user@smarthome.io / User@123\n• Guest: guest@smarthome.io / Guest@123"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ── 5. Build Pipeline ───────────────────────────────────────────────────────
var app = builder.Build();

// Run SQL Migrations automatically if configured
using (var scope = app.Services.CreateScope())
{
    var migrator = scope.ServiceProvider.GetService<SqlDatabaseMigrator>();
    if (migrator != null)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        try
        {
            logger.LogInformation("Executing automated SQL Server migrations on startup...");
            await migrator.MigrateAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database migration failed during application initialization.");
        }
    }
}

// ── 6. HTTP Pipeline & Middleware ──────────────────────────────────────────
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Smart Home API v1");
        c.RoutePrefix = "swagger";
    });
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

// Map Health check
app.MapHealthChecks("/health");

// Map Web MVC Route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Appliance}/{action=Index}/{id?}");

// Map REST API routes
app.MapControllers();

// Map Real-Time SignalR WebSockets Hub
app.MapHub<ApplianceHub>("/hubs/appliances");

app.Run();

// Make Program public for WebApplicationFactory in integration tests
public partial class Program { }
