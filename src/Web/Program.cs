using Application;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Web;

// Sole composition root. Wires the Application use cases to the
// EfCatalogStore on catalog.db beside the app (override with the
// Catalog:DbPath setting or the CATALOG_DB_PATH environment variable),
// Serilog console logging via AddCatalogLogging, the Minimal API, and
// the Razor Pages UI.
var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddCatalogLogging();

// The database path is resolved per scope (not once at startup) so test
// hosts that add configuration after the entry point runs — such as
// WebApplicationFactory.ConfigureAppConfiguration — still take effect.
builder.Services.AddDbContext<CatalogDbContext>((provider, options) =>
{
    var configuration = provider.GetRequiredService<IConfiguration>();
    var configured = configuration["Catalog:DbPath"];
    if (string.IsNullOrWhiteSpace(configured))
    {
        configured = Environment.GetEnvironmentVariable("CATALOG_DB_PATH");
    }

    var dbPath = string.IsNullOrWhiteSpace(configured)
        ? Path.Combine(AppContext.BaseDirectory, "catalog.db")
        : configured;
    // Pooling is disabled so every store open is a fresh file open. The
    // showcase runs at low concurrency, and fresh opens keep store faults
    // (a deleted or corrupted file) deterministic instead of masked by
    // pooled handles opened before the fault. The default command timeout
    // (seconds) bounds a contended store: the driver aborts a statement
    // still waiting on a lock after 3 seconds, so a wedged store answers
    // 503 with a safe retry affordance instead of hanging.
    options.UseSqlite($"Data Source={dbPath};Pooling=False;Default Timeout=3");
});
builder.Services.AddScoped<ICatalogStore, EfCatalogStore>();
builder.Services.AddScoped<CreateItem>();
builder.Services.AddScoped<ListItems>();
builder.Services.AddScoped<GetItemById>();
builder.Services.AddSingleton<FormIdempotency>();
builder.Services.AddRazorPages();

var app = builder.Build();

// Apply pending EF Core migrations from src/Infrastructure/Migrations at
// startup instead of creating the schema implicitly.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Database.Migrate();
}

CatalogEndpoints.MapCatalogApi(app);
app.MapRazorPages();
app.MapGet(
    "/",
    () => Results.Redirect("/catalog"));

app.Run();

public partial class Program
{
}
