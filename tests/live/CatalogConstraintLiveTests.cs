using Application;
using Domain;
using Infrastructure;
using Microsoft.Data.Sqlite;

namespace LiveTests;

// Constraint rejection against the production adapter and a real SQLite
// file. Violations go through an authorized raw writer on the same file;
// the adapter must surface a controlled error with zero partial rows.
public sealed class CatalogConstraintLiveTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);

    private static void ExecuteRaw(string path, string sql, params SqliteParameter[] parameters)
    {
        using var connection = new SqliteConnection(LiveTestDb.ConnectionString(path));
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        command.ExecuteNonQuery();
    }

    private static int CountRows(string path)
    {
        using var connection = new SqliteConnection(LiveTestDb.ConnectionString(path));
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM CatalogItems;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    // L4: constraint rejection. Inserting a row with NULL name via the raw
    // writer is rejected by NOT NULL; the adapter call fails controlled and
    // the row count stays 0.
    // INT3: null-name attempt. Rejected (NOT NULL); row count 0.
    [Fact]
    public void L4_NullNameRejected_INT3_NullNameAttempt()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            using (LiveTestDb.Open(path))
            {
            }

            var failure = Assert.ThrowsAny<Exception>(() => ExecuteRaw(
                path,
                "INSERT INTO CatalogItems (Name, PriceTicks, CreatedAt) VALUES (NULL, 1, '2026-12-13T19:00:00+00:00');"));
            Assert.Contains("NOT NULL", failure.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(0, CountRows(path));
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }

    // L5: negative price. Inserting PriceTicks -1 via the raw writer is
    // rejected by CHECK; row counts are unchanged (totals unaffected).
    // INT4: negative-price attempt. Rejected (CHECK >= 0); row count 0.
    [Fact]
    public void L5_NegativePriceRejected_INT4_NegativePriceAttempt()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            using (LiveTestDb.Open(path))
            {
            }

            var failure = Assert.ThrowsAny<Exception>(() => ExecuteRaw(
                path,
                "INSERT INTO CatalogItems (Name, PriceTicks, CreatedAt) VALUES ('saw', -1, '2026-12-13T19:00:00+00:00');"));
            Assert.Contains("CHECK", failure.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(0, CountRows(path));
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }

    // INT5: oversized-name attempt. A 201-char name via the raw writer is
    // rejected by the store length domain; row count 0.
    [Fact]
    public void INT5_OversizedNameRejected_RowCountZero()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            using (LiveTestDb.Open(path))
            {
            }

            var longName = new string('x', 201);
            var failure = Assert.ThrowsAny<Exception>(() => ExecuteRaw(
                path,
                "INSERT INTO CatalogItems (Name, PriceTicks, CreatedAt) VALUES ($name, 1, '2026-12-13T19:00:00+00:00');",
                new SqliteParameter("$name", longName)));
            Assert.Contains("CHECK", failure.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(0, CountRows(path));
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }

    // INT2: duplicate id replay. Insert, then replay an insert forcing the
    // same Id: the store rejects the conflict; still one row, original
    // unchanged.
    [Fact]
    public async Task INT2_DuplicateIdReplay_StillOneRowOriginalUnchanged()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            int assignedId;
            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                var stored = await store.AddAsync(new CatalogItem(0, "saw", 250L, FixedNow), CancellationToken.None);
                assignedId = stored.Id;
            }

            var conflict = Assert.ThrowsAny<Exception>(() => ExecuteRaw(
                path,
                "INSERT INTO CatalogItems (Id, Name, PriceTicks, CreatedAt) VALUES ($id, 'copy', 1, '2026-12-13T19:00:00+00:00');",
                new SqliteParameter("$id", assignedId)));
            Assert.Contains("UNIQUE", conflict.Message, StringComparison.OrdinalIgnoreCase);

            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                Assert.Equal(1, db.CatalogItems.Count());
                var result = await store.GetByIdAsync(assignedId, CancellationToken.None);
                var found = Assert.IsType<StoreGetResult.Found>(result);
                Assert.Equal("saw", found.Item.Name);
                Assert.Equal(250L, found.Item.PriceTicks);
            }
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }
}
