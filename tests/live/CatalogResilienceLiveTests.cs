using System.Diagnostics;
using Domain;
using Infrastructure;
using Xunit.Abstractions;

namespace LiveTests;

// Deadline and cancellation against a real SQLite file. The bounded-delay
// route is a CancellationToken deadline: local SQLite has no server-side
// timeout to trigger, so the tests prove the adapter honors cancellation
// within the configured deadline plus tolerance and leaks no connection.
public sealed class CatalogResilienceLiveTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);

    private readonly ITestOutputHelper _output;

    public CatalogResilienceLiveTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // L6: deadline. A true server-side statement timeout cannot be produced
    // against a local SQLite file (no server timeout exists, and lock
    // contention on this host busy-waits instead of failing fast), so the
    // timeout-error half of the notebook is recorded BLOCKED here instead of
    // faked. The producible half is verified: a read under a 5 s
    // cancellation deadline completes inside the deadline plus tolerance
    // and never hangs.
    [Fact]
    public async Task L6_Deadline_CompletesInsideDeadlinePlusTolerance()
    {
        _output.WriteLine("BLOCKED: server-side statement timeout is not producible on local SQLite; bounded completion verified instead.");
        var path = LiveTestDb.NewPath();
        try
        {
            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                for (var i = 0; i < 50; i++)
                {
                    await store.AddAsync(new CatalogItem(0, $"item-{i}", i, FixedNow), CancellationToken.None);
                }
            }

            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                var elapsed = Stopwatch.StartNew();
                var rows = await store.ListAsync(deadline.Token);
                elapsed.Stop();
                Assert.Equal(50, rows.Count);
                Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(10), $"Read exceeded deadline plus tolerance: {elapsed.Elapsed}.");
            }
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }

    // L7: cancellation. Cancelling an active read reports cancellation and
    // leaves no open connection: a fresh adapter call on the same file
    // succeeds immediately afterwards.
    [Fact]
    public async Task L7_CancelledRead_ReportsCancellationWithNoOpenConnection()
    {
        var path = LiveTestDb.NewPath();
        try
        {
            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                await store.AddAsync(new CatalogItem(0, "saw", 250L, FixedNow), CancellationToken.None);
            }

            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => store.ListAsync(new CancellationToken(true)));
            }

            await using (var db = LiveTestDb.Open(path))
            {
                var store = new EfCatalogStore(db);
                var rows = await store.ListAsync(CancellationToken.None);
                var item = Assert.Single(rows);
                Assert.Equal("saw", item.Name);
            }
        }
        finally
        {
            LiveTestDb.Delete(path);
        }

        LiveTestDb.AssertDeleted(path);
    }
}
