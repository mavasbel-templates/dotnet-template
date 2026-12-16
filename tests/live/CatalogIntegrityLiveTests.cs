using Application;
using Domain;
using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LiveTests;

// Committed-state invariants against a real SQLite file: concurrency and
// corruption recovery. One SaveChanges per insert; committed-state reads
// come from an independent connection after transactions settle.
public sealed class CatalogIntegrityLiveTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);

    private static async Task InsertWithBusyRetryAsync(string path, string name, long priceTicks)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var db = LiveTestDb.Open(path);
                var store = new EfCatalogStore(db);
                await store.AddAsync(new CatalogItem(0, name, priceTicks, FixedNow), CancellationToken.None);
                return;
            }
            catch (SqliteException ex)
                when (attempt < 5 &&
                    (ex.Message.Contains("locked", StringComparison.OrdinalIgnoreCase) ||
                        ex.Message.Contains("busy", StringComparison.OrdinalIgnoreCase)))
            {
                await Task.Delay(50);
            }
        }
    }

    // INT6: concurrent inserts. Two writers each insert a distinct item
    // against one file; both commit with distinct ids, row count 2, no lost
    // write. SQLite serializes the writes; the loser retries on busy/locked.
    [Fact]
    public async Task INT6_ConcurrentInserts_BothCommitWithDistinctIds()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            using (LiveTestDb.Open(path))
            {
            }

            await Task.WhenAll(
                InsertWithBusyRetryAsync(path, "first", 10L),
                InsertWithBusyRetryAsync(path, "second", 20L));

            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                var rows = await store.ListAsync(CancellationToken.None);
                Assert.Equal(2, rows.Count);
                Assert.Equal(2, rows.Select(item => item.Id).Distinct().Count());
                Assert.Equal(["first", "second"], rows.OrderBy(static item => item.Id).Select(item => item.Name));
            }
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }

    // INT7: corruption recovery. In a disposable copy, deliberately corrupt
    // one row's PriceTicks to -1 with an approved fault fixture (raw writer
    // with CHECK enforcement bypassed for that connection only). The
    // independent reconciliation query reports a nonzero violation and the
    // use case surfaces a dependency-data error instead of hiding it behind
    // an ordinary read. Restore the copy from the known-good snapshot, then
    // verify the exact snapshot digest, violation count 0, and one new
    // successful insert. Suspect history is never rewritten: the restore is
    // an explicit delete plus re-insert recorded here.
    [Fact]
    public async Task INT7_CorruptionDetectedBeforeRestore_RestoredDigestMatches()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            int victimId;
            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                var stored = await store.AddAsync(new CatalogItem(0, "saw", 250L, FixedNow), CancellationToken.None);
                victimId = stored.Id;
            }

            var snapshotDigest = "saw|250|2026-12-13T19:00:00.0000000+00:00";

            using (var connection = new SqliteConnection(LiveTestDb.ConnectionString(path)))
            {
                connection.Open();
                using (var pragma = connection.CreateCommand())
                {
                    pragma.CommandText = "PRAGMA ignore_check_constraints=ON;";
                    pragma.ExecuteNonQuery();
                }

                using (var corrupt = connection.CreateCommand())
                {
                    corrupt.CommandText = "UPDATE CatalogItems SET PriceTicks = -1 WHERE Id = $id;";
                    corrupt.Parameters.AddWithValue("$id", victimId);
                    Assert.Equal(1, corrupt.ExecuteNonQuery());
                }
            }

            int violations;
            using (var connection = new SqliteConnection(LiveTestDb.ConnectionString(path)))
            {
                connection.Open();
                using var violationsQuery = connection.CreateCommand();
                violationsQuery.CommandText = "SELECT COUNT(*) FROM CatalogItems WHERE PriceTicks < 0;";
                violations = Convert.ToInt32(violationsQuery.ExecuteScalar());
            }

            Assert.Equal(1, violations);

            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                var reader = new GetItemById(store);
                var outcome = await reader.ExecuteAsync(victimId, FixedNow, CancellationToken.None);
                var failed = Assert.IsType<GetItemResult.StoreFailed>(outcome);
                Assert.Equal("PriceTicks:negative", failed.Error.Reason);
            }

            await using (var db = LiveTestDb.Open(path))
            {
                await db.CatalogItems.ExecuteDeleteAsync();
                var store = new EfCatalogStore(db);
                await store.AddAsync(new CatalogItem(0, "saw", 250L, FixedNow), CancellationToken.None);
            }

            using (var connection = new SqliteConnection(LiveTestDb.ConnectionString(path)))
            {
                connection.Open();
                using var digestQuery = connection.CreateCommand();
                digestQuery.CommandText = "SELECT Name || '|' || PriceTicks || '|' || CreatedAt FROM CatalogItems;";
                var digest = Convert.ToString(digestQuery.ExecuteScalar());
                Assert.Equal(snapshotDigest, digest);

                using var violationsQuery = connection.CreateCommand();
                violationsQuery.CommandText = "SELECT COUNT(*) FROM CatalogItems WHERE PriceTicks < 0;";
                Assert.Equal(0, Convert.ToInt32(violationsQuery.ExecuteScalar()));
            }

            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                var stored = await store.AddAsync(new CatalogItem(0, "hammer", 99L, FixedNow), CancellationToken.None);
                Assert.True(stored.Id > 0);
                Assert.Equal(2, await db.CatalogItems.CountAsync());
            }
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }
}
