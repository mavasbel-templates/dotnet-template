using Application;
using Domain;

namespace ComponentTests;

// UC-1 through the inbound port with a recording ICatalogStore fake.
// Fixed clock 2026-12-13T19:00:00Z; deterministic ids.
public sealed class ListItemsComponentTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);

    // C5: list seeded. Stored ids 1, 2, 3; all three in Id-ascending order,
    // exactly one list call.
    [Fact]
    public async Task C5_ListSeeded_ReturnsAllRowsInIdOrderWithOneListCall()
    {
        var store = new RecordingCatalogStore();
        store.Seed(
            new CatalogItem(3, "third", 30L, FixedNow),
            new CatalogItem(1, "first", 10L, FixedNow),
            new CatalogItem(2, "second", 20L, FixedNow));
        var useCase = new ListItems(store);

        var result = await useCase.ExecuteAsync(FixedNow, CancellationToken.None);

        var listed = Assert.IsType<ListItemsResult.Listed>(result);
        Assert.Equal([1, 2, 3], listed.Items.Select(item => item.Id));
        Assert.Equal(["first", "second", "third"], listed.Items.Select(item => item.Name));
        Assert.Equal(1, store.ListCalls);
        Assert.Equal(0, store.CompletedAdds);
    }

    // Negative control for C5: a fake returning a duplicate id must fail the
    // list-ordering oracle, proving the oracle detects ordering defects
    // instead of passing vacuously.
    [Fact]
    public async Task DuplicateIds_DoNotSatisfyTheOrderingOracle()
    {
        var store = new RecordingCatalogStore();
        store.Seed(
            new CatalogItem(1, "first", 10L, FixedNow),
            new CatalogItem(1, "copy", 10L, FixedNow),
            new CatalogItem(2, "second", 20L, FixedNow));
        var useCase = new ListItems(store);

        var result = await useCase.ExecuteAsync(FixedNow, CancellationToken.None);

        var listed = Assert.IsType<ListItemsResult.Listed>(result);
        var ids = listed.Items.Select(item => item.Id).ToList();
        Assert.NotEqual([1, 2, 3], ids);
        Assert.NotEqual(ids.Count, ids.Distinct().Count());
    }

    // C6: list empty. Zero rows; exactly one list call.
    [Fact]
    public async Task C6_ListEmpty_ReturnsEmptyListWithOneListCall()
    {
        var store = new RecordingCatalogStore();
        var useCase = new ListItems(store);

        var result = await useCase.ExecuteAsync(FixedNow, CancellationToken.None);

        var listed = Assert.IsType<ListItemsResult.Listed>(result);
        Assert.Empty(listed.Items);
        Assert.Equal(1, store.ListCalls);
        Assert.Equal(0, store.CompletedAdds);
    }
}
