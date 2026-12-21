using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace LiveTests;

// EF Core migration path against real SQLite files: fresh apply, idempotent
// re-apply, rollback/re-apply, and failure on an invalid database file.
public sealed class MigrationLiveTests
{
    private static CatalogDbContext OpenWithoutMigrating(string path)
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseSqlite(LiveTestDb.ConnectionString(path))
            .Options;
        return new CatalogDbContext(options);
    }

    private static int CountRows(string path, string table)
    {
        using var connection = new SqliteConnection(LiveTestDb.ConnectionString(path));
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {table};";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    // MG1: a fresh empty file is migrated to the data-model schema and the
    // migration history records InitialCreate with no pending migrations.
    [Fact]
    public async Task MG1_FreshDatabase_MigrateCreatesSchemaAndHistory()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            await using var db = OpenWithoutMigrating(path);
            await db.Database.MigrateAsync();

            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
            var initial = Assert.Single(applied);
            Assert.EndsWith("_InitialCreate", initial, StringComparison.Ordinal);
            Assert.Equal(1, CountRows(path, "__EFMigrationsHistory"));

            using var connection = new SqliteConnection(LiveTestDb.ConnectionString(path));
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT sql FROM sqlite_master WHERE type='table' AND name='CatalogItems';";
            var sql = (await command.ExecuteScalarAsync())?.ToString();
            Assert.NotNull(sql);
            Assert.Contains("\"CatalogItems\"", sql, StringComparison.Ordinal);
            Assert.Contains("CONSTRAINT \"CK_CatalogItems_Name_Length\" CHECK (length(Name) BETWEEN 1 AND 200)", sql, StringComparison.Ordinal);
            Assert.Contains("CONSTRAINT \"CK_CatalogItems_PriceTicks_NonNegative\" CHECK (PriceTicks >= 0)", sql, StringComparison.Ordinal);
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }

    // MG2: applying migrations to an already migrated file is a no-op and
    // leaves one history row and no pending migration.
    [Fact]
    public async Task MG2_MigrateTwice_IsIdempotent()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            await using (var first = OpenWithoutMigrating(path))
            {
                await first.Database.MigrateAsync();
            }

            await using (var second = OpenWithoutMigrating(path))
            {
                await second.Database.MigrateAsync();
                Assert.Empty(await second.Database.GetPendingMigrationsAsync());
                Assert.Single(await second.Database.GetAppliedMigrationsAsync());
            }

            Assert.Equal(1, CountRows(path, "__EFMigrationsHistory"));
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }

    // MG3: the migration supports rollback to an empty schema and re-apply,
    // restoring the same CatalogItems table and CHECK constraints.
    [Fact]
    public async Task MG3_MigrationDownAndUp_RestoresSchema()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            await using var db = OpenWithoutMigrating(path);
            await db.Database.MigrateAsync();
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("0");

            using (var connection = new SqliteConnection(LiveTestDb.ConnectionString(path)))
            {
                await connection.OpenAsync();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='CatalogItems';";
                Assert.Equal(0, Convert.ToInt32(await command.ExecuteScalarAsync()));
            }

            await db.Database.MigrateAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.Equal(0, CountRows(path, "CatalogItems"));
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }

    // MG4: a file that is not a valid SQLite database fails migration at
    // startup instead of being treated as an empty database.
    [Fact]
    public async Task MG4_CorruptDatabaseFile_MigrateFails()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            await File.WriteAllTextAsync(path, "not a sqlite database");
            await using var db = OpenWithoutMigrating(path);
            var failure = await Assert.ThrowsAnyAsync<SqliteException>(() => db.Database.MigrateAsync());
            Assert.Contains("not a database", failure.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }
}
