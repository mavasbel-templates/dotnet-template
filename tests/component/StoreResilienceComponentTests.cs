using Application;
using Domain;

namespace ComponentTests;

// Fault, data-error, and cancellation paths through the inbound ports with a
// recording ICatalogStore fake. Fixed clock 2026-12-13T19:00:00Z.
public sealed class StoreResilienceComponentTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);

    // C7: malformed stored row. Row with a blank name is a dependency-data
    // error: no item is fabricated, the read is counted, zero writes happen.
    [Fact]
    public async Task C7_MalformedStoredRow_ReturnsDependencyDataError()
    {
        var store = new RecordingCatalogStore();
        store.Seed(new CatalogItem(1, "   ", 250L, FixedNow));
        var useCase = new GetItemById(store);

        var result = await useCase.ExecuteAsync(1, FixedNow, CancellationToken.None);

        var failed = Assert.IsType<GetItemResult.StoreFailed>(result);
        Assert.Equal("Name:blank", failed.Error.Reason);
        Assert.Equal(1, store.GetCalls);
        Assert.Equal(0, store.CompletedAdds);
    }

    // C8: store failure. Throw on write maps to a retryable dependency error;
    // zero success observations.
    [Fact]
    public async Task C8_StoreFailureOnWrite_ReturnsDependencyError()
    {
        var store = new RecordingCatalogStore { ThrowOnAdd = true };
        var useCase = new CreateItem(store);

        var result = await useCase.ExecuteAsync(new CreateItemRequest("saw", 250L), FixedNow, CancellationToken.None);

        var failed = Assert.IsType<CreateItemResult.StoreFailed>(result);
        Assert.Equal("store down", failed.Error.Reason);
        Assert.Equal(0, store.CompletedAdds);
        Assert.Empty(store.AddedInputs);
    }

    // C9: cancelled before write. Cancellation is observed; no write call
    // completes.
    [Fact]
    public async Task C9_CancelledBeforeWrite_PropagatesCancellationWithNoCompletedWrite()
    {
        var store = new RecordingCatalogStore();
        var useCase = new CreateItem(store);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => useCase.ExecuteAsync(new CreateItemRequest("saw", 250L), FixedNow, new CancellationToken(true)));

        Assert.Equal(0, store.CompletedAdds);
        Assert.Empty(store.AddedInputs);
    }
}
