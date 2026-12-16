using Application;
using Domain;

namespace ComponentTests;

// UC-3 through the inbound port with a recording ICatalogStore fake.
// Fixed clock 2026-12-13T19:00:00Z; deterministic ids.
public sealed class GetItemComponentTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);

    // C3: get existing. Stored (1, "saw", 250); exactly one store read of id 1.
    [Fact]
    public async Task C3_GetExisting_ReturnsItemWithExactlyOneRead()
    {
        var store = new RecordingCatalogStore();
        store.Seed(new CatalogItem(1, "saw", 250L, FixedNow));
        var useCase = new GetItemById(store);

        var result = await useCase.ExecuteAsync(1, FixedNow, CancellationToken.None);

        var found = Assert.IsType<GetItemResult.Found>(result);
        Assert.Equal(1, found.Item.Id);
        Assert.Equal("saw", found.Item.Name);
        Assert.Equal(250L, found.Item.PriceTicks);
        Assert.Equal([1], store.ReadIds);
        Assert.Equal(1, store.GetCalls);
        Assert.Equal(0, store.CompletedAdds);
    }

    // C4: get unknown id. Not-found error; exactly one read, zero writes.
    [Fact]
    public async Task C4_GetUnknownId_ReturnsMissingWithOneReadAndZeroWrites()
    {
        var store = new RecordingCatalogStore();
        var useCase = new GetItemById(store);

        var result = await useCase.ExecuteAsync(99, FixedNow, CancellationToken.None);

        var missing = Assert.IsType<GetItemResult.Missing>(result);
        Assert.Equal(99, missing.Error.Id);
        Assert.Equal([99], store.ReadIds);
        Assert.Equal(1, store.GetCalls);
        Assert.Equal(0, store.CompletedAdds);
    }
}
