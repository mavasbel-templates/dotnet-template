using Application;
using Domain;

namespace UnitTests;

// UC-3 through the inbound use case with a fake ICatalogStore.
public sealed class GetItemByIdTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ExistingId_ReturnsItemWithOneStoreRead()
    {
        var store = new FakeCatalogStore();
        store.Seed(new CatalogItem(1, "saw", 250L, FixedNow));
        var useCase = new GetItemById(store);

        var result = await useCase.ExecuteAsync(1, FixedNow, CancellationToken.None);

        var found = Assert.IsType<GetItemResult.Found>(result);
        Assert.Equal(1, found.Item.Id);
        Assert.Equal("saw", found.Item.Name);
        Assert.Equal(250L, found.Item.PriceTicks);
        Assert.Equal(1, store.GetCalls);
    }

    [Fact]
    public async Task UnknownId_ReturnsMissingWithOneReadAndNoWrite()
    {
        var store = new FakeCatalogStore();
        var useCase = new GetItemById(store);

        var result = await useCase.ExecuteAsync(99, FixedNow, CancellationToken.None);

        var missing = Assert.IsType<GetItemResult.Missing>(result);
        Assert.Equal(99, missing.Error.Id);
        Assert.Equal(1, store.GetCalls);
        Assert.Equal(0, store.CompletedAdds);
    }

    [Fact]
    public async Task MalformedStoredRow_ReturnsStoreFailedWithoutFabricatingAnItem()
    {
        var store = new FakeCatalogStore();
        store.Seed(new CatalogItem(1, "   ", 250L, FixedNow));
        var useCase = new GetItemById(store);

        var result = await useCase.ExecuteAsync(1, FixedNow, CancellationToken.None);

        var failed = Assert.IsType<GetItemResult.StoreFailed>(result);
        Assert.Equal("Name:blank", failed.Error.Reason);
        Assert.Equal(1, store.GetCalls);
        Assert.Equal(0, store.CompletedAdds);
    }

    [Fact]
    public async Task StoreFailure_ReturnsStoreFailed()
    {
        var store = new FakeCatalogStore { ThrowOnGet = true };
        var useCase = new GetItemById(store);

        var result = await useCase.ExecuteAsync(1, FixedNow, CancellationToken.None);

        var failed = Assert.IsType<GetItemResult.StoreFailed>(result);
        Assert.Equal("store down", failed.Error.Reason);
    }

    [Fact]
    public async Task CancelledToken_PropagatesCancellation()
    {
        var store = new FakeCatalogStore();
        store.Seed(new CatalogItem(1, "saw", 250L, FixedNow));
        var useCase = new GetItemById(store);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => useCase.ExecuteAsync(1, FixedNow, new CancellationToken(true)));

        Assert.Equal(0, store.GetCalls);
    }
}
