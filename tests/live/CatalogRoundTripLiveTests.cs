using Application;
using Domain;
using Infrastructure;

namespace LiveTests;

// Positive round trips against the production EfCatalogStore adapter and a
// real SQLite file. Fixed clock 2026-12-13T19:00:00Z; unique db file per test.
public sealed class CatalogRoundTripLiveTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);

    // L1: positive round trip. Insert ("saw", 250) through the adapter, read
    // back by id: same name, priceTicks 250, store-assigned id > 0,
    // CreatedAt round-trips exactly.
    // INT1: successful commit. One row, id > 0, row count 1.
    [Fact]
    public async Task L1_PositiveRoundTrip_INT1_SuccessfulCommit()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            CatalogItem stored;
            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                stored = await store.AddAsync(new CatalogItem(0, "saw", 250L, FixedNow), CancellationToken.None);
                Assert.True(stored.Id > 0, "Store must assign an id greater than zero.");
            }

            await using (var db = LiveTestDb.Open(path))
            {
                Assert.Equal(1, db.CatalogItems.Count());
                var store = new EfCatalogStore(db);
                var result = await store.GetByIdAsync(stored.Id, CancellationToken.None);
                var found = Assert.IsType<StoreGetResult.Found>(result);
                Assert.Equal("saw", found.Item.Name);
                Assert.Equal(250L, found.Item.PriceTicks);
                Assert.Equal(stored.Id, found.Item.Id);
                Assert.Equal(FixedNow, found.Item.CreatedAt);
            }
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }

    // L2: list order. Insert three rows through the adapter; the listing is
    // Id-ascending with count 3.
    [Fact]
    public async Task L2_ListOrder_IsIdAscendingWithCount3()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                await store.AddAsync(new CatalogItem(0, "first", 10L, FixedNow), CancellationToken.None);
                await store.AddAsync(new CatalogItem(0, "second", 20L, FixedNow), CancellationToken.None);
                await store.AddAsync(new CatalogItem(0, "third", 30L, FixedNow), CancellationToken.None);
            }

            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                var rows = await store.ListAsync(CancellationToken.None);
                Assert.Equal(3, rows.Count);
                Assert.Equal(rows.Select(item => item.Id).OrderBy(static id => id), rows.Select(item => item.Id));
                Assert.Equal(["first", "second", "third"], rows.Select(item => item.Name));
            }
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }

    // L3: missing row. Reading an unused id reports the port not-found
    // outcome, distinct from access denial (no exception, no item).
    [Fact]
    public async Task L3_MissingRow_ReturnsNotFound()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                var result = await store.GetByIdAsync(999, CancellationToken.None);
                var missing = Assert.IsType<StoreGetResult.Missing>(result);
                Assert.Equal(999, missing.Id);
            }
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }
}
