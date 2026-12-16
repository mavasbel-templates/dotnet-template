using Application;

namespace UnitTests;

// UC-2 through the inbound use case with a fake ICatalogStore.
public sealed class CreateItemTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ValidRequest_StoresItemWithStampedInstantAndAssignedId()
    {
        var store = new FakeCatalogStore();
        var useCase = new CreateItem(store);

        var result = await useCase.ExecuteAsync(new CreateItemRequest("saw", 250L), FixedNow, CancellationToken.None);

        var created = Assert.IsType<CreateItemResult.Created>(result);
        Assert.Equal(1, created.Item.Id);
        Assert.Equal("saw", created.Item.Name);
        Assert.Equal(250L, created.Item.PriceTicks);
        Assert.Equal(FixedNow, created.Item.CreatedAt);
        var input = Assert.Single(store.AddedInputs);
        Assert.Equal(0, input.Id);
        Assert.Equal("saw", input.Name);
        Assert.Equal(250L, input.PriceTicks);
        Assert.Equal(FixedNow, input.CreatedAt);
        Assert.Equal(1, store.CompletedAdds);
    }

    [Fact]
    public async Task EmptyName_ReturnsRejectedAndNeverTouchesStore()
    {
        var store = new FakeCatalogStore();
        var useCase = new CreateItem(store);

        var result = await useCase.ExecuteAsync(new CreateItemRequest(string.Empty, 250L), FixedNow, CancellationToken.None);

        var rejected = Assert.IsType<CreateItemResult.Rejected>(result);
        Assert.Equal([new Domain.FieldError("Name", "empty")], rejected.Error.Errors);
        Assert.Empty(store.AddedInputs);
        Assert.Equal(0, store.CompletedAdds);
    }

    [Fact]
    public async Task BlankName_ReturnsRejectedAndNeverTouchesStore()
    {
        var store = new FakeCatalogStore();
        var useCase = new CreateItem(store);

        var result = await useCase.ExecuteAsync(new CreateItemRequest("   ", 250L), FixedNow, CancellationToken.None);

        Assert.IsType<CreateItemResult.Rejected>(result);
        Assert.Equal(0, store.CompletedAdds);
    }

    [Fact]
    public async Task TooLongName_ReturnsRejectedAndNeverTouchesStore()
    {
        var store = new FakeCatalogStore();
        var useCase = new CreateItem(store);

        var result = await useCase.ExecuteAsync(new CreateItemRequest(new string('x', 201), 250L), FixedNow, CancellationToken.None);

        var rejected = Assert.IsType<CreateItemResult.Rejected>(result);
        Assert.Equal([new Domain.FieldError("Name", "too-long")], rejected.Error.Errors);
        Assert.Equal(0, store.CompletedAdds);
    }

    [Fact]
    public async Task NegativePrice_ReturnsRejectedAndNeverTouchesStore()
    {
        var store = new FakeCatalogStore();
        var useCase = new CreateItem(store);

        var result = await useCase.ExecuteAsync(new CreateItemRequest("saw", -1L), FixedNow, CancellationToken.None);

        var rejected = Assert.IsType<CreateItemResult.Rejected>(result);
        Assert.Equal([new Domain.FieldError("PriceTicks", "negative")], rejected.Error.Errors);
        Assert.Equal(0, store.CompletedAdds);
    }

    [Fact]
    public async Task BadNameAndPrice_ReturnsBothFieldErrors()
    {
        var store = new FakeCatalogStore();
        var useCase = new CreateItem(store);

        var result = await useCase.ExecuteAsync(new CreateItemRequest(string.Empty, -5L), FixedNow, CancellationToken.None);

        var rejected = Assert.IsType<CreateItemResult.Rejected>(result);
        Assert.Equal(
            [new Domain.FieldError("Name", "empty"), new Domain.FieldError("PriceTicks", "negative")],
            rejected.Error.Errors);
        Assert.Equal(0, store.CompletedAdds);
    }

    [Fact]
    public async Task MaxPrice_StaysValidThroughTheUseCase()
    {
        var store = new FakeCatalogStore();
        var useCase = new CreateItem(store);

        var result = await useCase.ExecuteAsync(new CreateItemRequest("saw", long.MaxValue), FixedNow, CancellationToken.None);

        var created = Assert.IsType<CreateItemResult.Created>(result);
        Assert.Equal(long.MaxValue, created.Item.PriceTicks);
    }

    [Fact]
    public async Task StoreFailure_ReturnsStoreFailed()
    {
        var store = new FakeCatalogStore { ThrowOnAdd = true };
        var useCase = new CreateItem(store);

        var result = await useCase.ExecuteAsync(new CreateItemRequest("saw", 250L), FixedNow, CancellationToken.None);

        var failed = Assert.IsType<CreateItemResult.StoreFailed>(result);
        Assert.Equal("store down", failed.Error.Reason);
        Assert.Equal(0, store.CompletedAdds);
    }

    [Fact]
    public async Task CancelledToken_PropagatesCancellationWithoutCompletingAWrite()
    {
        var store = new FakeCatalogStore();
        var useCase = new CreateItem(store);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => useCase.ExecuteAsync(new CreateItemRequest("saw", 250L), FixedNow, new CancellationToken(true)));

        Assert.Equal(0, store.CompletedAdds);
    }
}
