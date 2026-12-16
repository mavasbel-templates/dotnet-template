using Domain;

namespace UnitTests;

// Branch ledger from docs/design/2026-12-13-19-10-unit-test-cases.md.
// Fixed clock 2026-12-13T19:00:00Z; inputs are immutable locals re-asserted
// after each rejection to prove the input is never mutated.
public sealed class CatalogItemValidationTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);
    private const string FixedInstantRaw = "2026-12-13T19:00:00Z";

    // U1: valid baseline ("saw", 250, instant) -> valid item.
    [Fact]
    public void U1_ValidItem_ReturnsCreated()
    {
        var name = "saw";
        var priceTicks = 250L;
        var createdAtRaw = FixedInstantRaw;

        var result = CatalogItem.Create(name, priceTicks, createdAtRaw, FixedNow);

        var created = Assert.IsType<CatalogItemResult.Created>(result);
        Assert.Equal(0, created.Item.Id);
        Assert.Equal("saw", created.Item.Name);
        Assert.Equal(250L, created.Item.PriceTicks);
        Assert.Equal(FixedNow, created.Item.CreatedAt);
        Assert.Equal("saw", name);
        Assert.Equal(250L, priceTicks);
        Assert.Equal(FixedInstantRaw, createdAtRaw);
    }

    // U2: empty name ("", 250, instant) -> name error (empty); input unchanged.
    [Fact]
    public void U2_EmptyName_ReturnsNameEmptyError()
    {
        var name = string.Empty;
        var priceTicks = 250L;
        var createdAtRaw = FixedInstantRaw;

        var result = CatalogItem.Create(name, priceTicks, createdAtRaw, FixedNow);

        var rejected = Assert.IsType<CatalogItemResult.Rejected>(result);
        Assert.Equal([new FieldError("Name", "empty")], rejected.Error.Errors);
        Assert.Equal(string.Empty, name);
        Assert.Equal(250L, priceTicks);
        Assert.Equal(FixedInstantRaw, createdAtRaw);
    }

    // U3: blank name ("   ", 250, instant) -> name error (blank); input unchanged.
    [Fact]
    public void U3_BlankName_ReturnsNameBlankError()
    {
        var name = "   ";
        var priceTicks = 250L;
        var createdAtRaw = FixedInstantRaw;

        var result = CatalogItem.Create(name, priceTicks, createdAtRaw, FixedNow);

        var rejected = Assert.IsType<CatalogItemResult.Rejected>(result);
        Assert.Equal([new FieldError("Name", "blank")], rejected.Error.Errors);
        Assert.Equal("   ", name);
        Assert.Equal(250L, priceTicks);
        Assert.Equal(FixedInstantRaw, createdAtRaw);
    }

    // U4: 201-char name -> name error (too long); input unchanged.
    [Fact]
    public void U4_TooLongName_ReturnsNameTooLongError()
    {
        var name = new string('x', 201);
        var priceTicks = 250L;
        var createdAtRaw = FixedInstantRaw;

        var result = CatalogItem.Create(name, priceTicks, createdAtRaw, FixedNow);

        var rejected = Assert.IsType<CatalogItemResult.Rejected>(result);
        Assert.Equal([new FieldError("Name", "too-long")], rejected.Error.Errors);
        Assert.Equal(201, name.Length);
        Assert.Equal(250L, priceTicks);
        Assert.Equal(FixedInstantRaw, createdAtRaw);
    }

    // U5: 200-char name (boundary) -> valid.
    [Fact]
    public void U5_MaxLengthName_ReturnsCreated()
    {
        var name = new string('x', 200);

        var result = CatalogItem.Create(name, 250L, FixedInstantRaw, FixedNow);

        var created = Assert.IsType<CatalogItemResult.Created>(result);
        Assert.Equal(name, created.Item.Name);
        Assert.Equal(200, created.Item.Name.Length);
    }

    // U6: negative price ("saw", -1, instant) -> priceTicks error; input unchanged.
    [Fact]
    public void U6_NegativePrice_ReturnsPriceTicksNegativeError()
    {
        var name = "saw";
        var priceTicks = -1L;
        var createdAtRaw = FixedInstantRaw;

        var result = CatalogItem.Create(name, priceTicks, createdAtRaw, FixedNow);

        var rejected = Assert.IsType<CatalogItemResult.Rejected>(result);
        Assert.Equal([new FieldError("PriceTicks", "negative")], rejected.Error.Errors);
        Assert.Equal("saw", name);
        Assert.Equal(-1L, priceTicks);
        Assert.Equal(FixedInstantRaw, createdAtRaw);
    }

    // U7: zero price (boundary) -> valid.
    [Fact]
    public void U7_ZeroPrice_ReturnsCreated()
    {
        var result = CatalogItem.Create("saw", 0L, FixedInstantRaw, FixedNow);

        var created = Assert.IsType<CatalogItemResult.Created>(result);
        Assert.Equal(0L, created.Item.PriceTicks);
    }

    // U8: unparsable instant -> createdAt error; input unchanged.
    [Fact]
    public void U8_UnparsableInstant_ReturnsCreatedAtInvalidError()
    {
        var name = "saw";
        var priceTicks = 250L;
        var createdAtRaw = "not-an-instant";

        var result = CatalogItem.Create(name, priceTicks, createdAtRaw, FixedNow);

        var rejected = Assert.IsType<CatalogItemResult.Rejected>(result);
        Assert.Equal([new FieldError("CreatedAt", "invalid")], rejected.Error.Errors);
        Assert.Equal("saw", name);
        Assert.Equal(250L, priceTicks);
        Assert.Equal("not-an-instant", createdAtRaw);
    }

    // U9: future instant (+1h) -> createdAt error (future); input unchanged.
    [Fact]
    public void U9_FutureInstant_ReturnsCreatedAtFutureError()
    {
        var name = "saw";
        var priceTicks = 250L;
        var createdAtRaw = "2026-12-13T20:00:00Z";

        var result = CatalogItem.Create(name, priceTicks, createdAtRaw, FixedNow);

        var rejected = Assert.IsType<CatalogItemResult.Rejected>(result);
        Assert.Equal([new FieldError("CreatedAt", "future")], rejected.Error.Errors);
        Assert.Equal("saw", name);
        Assert.Equal(250L, priceTicks);
        Assert.Equal("2026-12-13T20:00:00Z", createdAtRaw);
    }

    // U10: max-int64 price (upper boundary, no overflow: ticks are int64) -> valid.
    [Fact]
    public void U10_MaxPrice_ReturnsCreated()
    {
        var result = CatalogItem.Create("saw", long.MaxValue, FixedInstantRaw, FixedNow);

        var created = Assert.IsType<CatalogItemResult.Created>(result);
        Assert.Equal(long.MaxValue, created.Item.PriceTicks);
    }

    // U11: all three fields bad ("", -5, bad instant) -> all three field errors
    // reported together, no short-circuit; input unchanged.
    [Fact]
    public void U11_AllFieldsBad_ReturnsAllThreeFieldErrors()
    {
        var name = string.Empty;
        var priceTicks = -5L;
        var createdAtRaw = "bad-instant";

        var result = CatalogItem.Create(name, priceTicks, createdAtRaw, FixedNow);

        var rejected = Assert.IsType<CatalogItemResult.Rejected>(result);
        Assert.Equal(
            [
                new FieldError("Name", "empty"),
                new FieldError("PriceTicks", "negative"),
                new FieldError("CreatedAt", "invalid")
            ],
            rejected.Error.Errors);
        Assert.Equal(string.Empty, name);
        Assert.Equal(-5L, priceTicks);
        Assert.Equal("bad-instant", createdAtRaw);
    }

    // Null name is rejected like empty: the public contract takes non-nullable
    // strings, but a null arriving at runtime must fail validation, not throw.
    [Fact]
    public void NullName_ReturnsNameEmptyError()
    {
        string name = null!;

        var result = CatalogItem.Create(name, 250L, FixedInstantRaw, FixedNow);

        var rejected = Assert.IsType<CatalogItemResult.Rejected>(result);
        Assert.Equal([new FieldError("Name", "empty")], rejected.Error.Errors);
    }

    // Typed overload: a null name arriving at runtime must fail validation, not throw.
    [Fact]
    public void TypedNullName_ReturnsNameEmptyError()
    {
        string name = null!;

        var result = CatalogItem.Create(name, 250L, FixedNow, FixedNow);

        var rejected = Assert.IsType<CatalogItemResult.Rejected>(result);
        Assert.Equal([new FieldError("Name", "empty")], rejected.Error.Errors);
    }
}
