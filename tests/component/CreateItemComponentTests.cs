using Application;

namespace ComponentTests;

// UC-2 through the inbound port with a recording ICatalogStore fake.
// Fixed clock 2026-12-13T19:00:00Z; deterministic ids.
public sealed class CreateItemComponentTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);

    // C1: create valid. Fake assigns id 1; exactly one store write ("saw", 250).
    [Fact]
    public async Task C1_CreateValid_ReturnsItemWithId1AndOneWrite()
    {
        var store = new RecordingCatalogStore();
        var useCase = new CreateItem(store);

        var result = await useCase.ExecuteAsync(new CreateItemRequest("saw", 250L), FixedNow, CancellationToken.None);

        var created = Assert.IsType<CreateItemResult.Created>(result);
        Assert.Equal(1, created.Item.Id);
        Assert.Equal("saw", created.Item.Name);
        Assert.Equal(250L, created.Item.PriceTicks);
        Assert.Equal(FixedNow, created.Item.CreatedAt);
        var input = Assert.Single(store.AddedInputs);
        Assert.Equal("saw", input.Name);
        Assert.Equal(250L, input.PriceTicks);
        Assert.Equal(1, store.CompletedAdds);
        Assert.Equal(0, store.ListCalls);
        Assert.Equal(0, store.GetCalls);
    }

    // C2: create invalid. The store must not be called; named field error.
    [Fact]
    public async Task C2_CreateInvalid_ReturnsNamedFieldErrorWithZeroStoreCalls()
    {
        var store = new RecordingCatalogStore();
        var useCase = new CreateItem(store);

        var result = await useCase.ExecuteAsync(new CreateItemRequest(string.Empty, -1L), FixedNow, CancellationToken.None);

        var rejected = Assert.IsType<CreateItemResult.Rejected>(result);
        Assert.Contains(rejected.Error.Errors, error => error.Field == "Name");
        Assert.Empty(store.AddedInputs);
        Assert.Equal(0, store.CompletedAdds);
        Assert.Equal(0, store.ListCalls);
        Assert.Equal(0, store.GetCalls);
    }
}
