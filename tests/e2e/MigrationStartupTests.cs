using System.Net;
using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace E2ETests;

// Startup migration behaviour through the real composition root: an empty
// database receives every EF Core migration, and an invalid database file
// fails startup instead of serving requests.
public sealed class MigrationStartupTests
{
    // MG5: first host start on an empty file applies InitialCreate, records
    // it in __EFMigrationsHistory, and leaves no pending migration.
    [Fact]
    public async Task MG5_Startup_AppliesMigrationsOnEmptyDatabase()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var health = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            var applied = Assert.Single(await db.Database.GetAppliedMigrationsAsync());
            Assert.EndsWith("_InitialCreate", applied, StringComparison.Ordinal);

            using var connection = new SqliteConnection($"Data Source={dbPath}");
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM __EFMigrationsHistory;";
            Assert.Equal(1, Convert.ToInt32(await command.ExecuteScalarAsync()));
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }

        CatalogWebFactory.AssertDbDeleted(dbPath);
    }

    // MG6: a corrupt database file makes startup fail with a database error
    // rather than silently creating a different schema.
    [Fact]
    public async Task MG6_Startup_WithCorruptDatabaseFile_Fails()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            await File.WriteAllTextAsync(dbPath, "not a sqlite database");
            using var factory = new CatalogWebFactory(dbPath);
            var failure = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
            Assert.Contains("database", failure.ToString(), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }

        CatalogWebFactory.AssertDbDeleted(dbPath);
    }
}
