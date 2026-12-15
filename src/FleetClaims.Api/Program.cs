using System.Text.Json.Serialization;
using FleetClaims.Api.Data;
using FleetClaims.Api.Infrastructure;
using FleetClaims.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IClaimService, ClaimService>();

// SQL Server when a connection string is configured (docker compose does this);
// otherwise an in-memory database so `dotnet run` works with nothing installed.
var connectionString = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContext<FleetDbContext>(options =>
{
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        options.UseInMemoryDatabase(builder.Configuration["Database:InMemoryName"] ?? "fleetclaims");
    }
    else
    {
        options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
    }
});

builder.Services.AddHealthChecks().AddDbContextCheck<FleetDbContext>();

var app = builder.Build();

await InitializeDatabaseAsync(app);

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// The built Angular app is copied into wwwroot by the Dockerfile, so one process serves
// both the UI and the API. When wwwroot is empty (local dev) these are simply no-ops.
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.MapHealthChecks("/health");
// Deep links like /claims/12 get index.html. `nonfile` keeps real files (main.js, css) out of the
// fallback so static files serve them, and the regex keeps unknown /api/* paths as plain 404s.
app.MapFallbackToFile("/{*path:nonfile:regex(^(?!api/).*$)}", "index.html");

app.Run();

static async Task InitializeDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<FleetDbContext>();

    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
    }
    else
    {
        await db.Database.EnsureCreatedAsync();
    }

    await SeedData.ApplyAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow());
}

// Lets the integration tests reference the entry point with WebApplicationFactory<Program>.
public partial class Program;
