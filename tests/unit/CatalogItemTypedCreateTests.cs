using Domain;

namespace UnitTests;

// Typed overload of CatalogItem.Create: same rules without parsing.
// Used by the use cases to re-check stored rows.
public sealed class CatalogItemTypedCreateTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TypedValidItem_ReturnsCreated()
    {
        var result = CatalogItem.Create("saw", 250L, FixedNow, FixedNow);

        var created = Assert.IsType<CatalogItemResult.Created>(result);
        Assert.Equal("saw", created.Item.Name);
        Assert.Equal(250L, created.Item.PriceTicks);
        Assert.Equal(FixedNow, created.Item.CreatedAt);
    }

    [Fact]
    public void TypedFutureInstant_ReturnsCreatedAtFutureError()
    {
        var future = FixedNow.AddHours(1);

        var result = CatalogItem.Create("saw", 250L, future, FixedNow);

        var rejected = Assert.IsType<CatalogItemResult.Rejected>(result);
        Assert.Equal([new FieldError("CreatedAt", "future")], rejected.Error.Errors);
    }

    [Fact]
    public void TypedNegativePrice_ReturnsPriceTicksNegativeError()
    {
        var result = CatalogItem.Create("saw", -1L, FixedNow, FixedNow);

        var rejected = Assert.IsType<CatalogItemResult.Rejected>(result);
        Assert.Equal([new FieldError("PriceTicks", "negative")], rejected.Error.Errors);
    }
}
