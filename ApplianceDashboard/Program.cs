using ApplianceDashboard.Repositories;
using ApplianceDashboard.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Services ──────────────────────────────────────────────────────────────────
builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
    c.SwaggerDoc("v1", new() { Title = "Appliance Dashboard API", Version = "v1" }));

// Repository: use ADO.NET if connection string is configured, else in-memory (dev)
var connStr = builder.Configuration.GetConnectionString("ApplianceDb");
if (!string.IsNullOrWhiteSpace(connStr))
    builder.Services.AddSingleton<IApplianceRepository>(_ => new AdoApplianceRepository(connStr));
else
    builder.Services.AddSingleton<IApplianceRepository, InMemoryApplianceRepository>();

builder.Services.AddSingleton<ApplianceService>();

// ── Pipeline ──────────────────────────────────────────────────────────────────
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Appliance}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllers(); // Web API routes

app.Run();
