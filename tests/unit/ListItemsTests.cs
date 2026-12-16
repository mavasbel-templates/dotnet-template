using Application;
using Domain;

namespace UnitTests;

// UC-1 through the inbound use case with a fake ICatalogStore.
public sealed class ListItemsTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task SeededStore_ReturnsAllRowsInIdAscendingOrderWithOneListCall()
    {
        var store = new FakeCatalogStore();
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
    }

    [Fact]
    public async Task EmptyStore_ReturnsEmptyListWithOneListCall()
    {
        var store = new FakeCatalogStore();
        var useCase = new ListItems(store);

        var result = await useCase.ExecuteAsync(FixedNow, CancellationToken.None);

        var listed = Assert.IsType<ListItemsResult.Listed>(result);
        Assert.Empty(listed.Items);
        Assert.Equal(1, store.ListCalls);
    }

    [Fact]
    public async Task MalformedStoredRow_FailsTheWholeListing()
    {
        var store = new FakeCatalogStore();
        store.Seed(
            new CatalogItem(1, "saw", 250L, FixedNow),
            new CatalogItem(2, "   ", 10L, FixedNow));
        var useCase = new ListItems(store);

        var result = await useCase.ExecuteAsync(FixedNow, CancellationToken.None);

        var failed = Assert.IsType<ListItemsResult.StoreFailed>(result);
        Assert.Equal("Name:blank", failed.Error.Reason);
        Assert.Equal(1, store.ListCalls);
    }

    [Fact]
    public async Task StoreFailure_ReturnsStoreFailed()
    {
        var store = new FakeCatalogStore { ThrowOnList = true };
        var useCase = new ListItems(store);

        var result = await useCase.ExecuteAsync(FixedNow, CancellationToken.None);

        var failed = Assert.IsType<ListItemsResult.StoreFailed>(result);
        Assert.Equal("store down", failed.Error.Reason);
    }

    [Fact]
    public async Task CancelledToken_PropagatesCancellation()
    {
        var store = new FakeCatalogStore();
        store.Seed(new CatalogItem(1, "saw", 250L, FixedNow));
        var useCase = new ListItems(store);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => useCase.ExecuteAsync(FixedNow, new CancellationToken(true)));

        Assert.Equal(0, store.ListCalls);
    }
}
