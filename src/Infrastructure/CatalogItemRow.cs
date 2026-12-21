namespace Infrastructure;

// Persistence model for one row of CatalogItems. Mirrors the data-model
// document exactly: Id INTEGER PK autoincrement, Name TEXT NOT NULL,
// PriceTicks INTEGER NOT NULL, CreatedAt TEXT NOT NULL ISO-8601.
// The adapter maps rows to Domain.CatalogItem and new items to rows; EF Core
// types and this entity stay inside Infrastructure.
public sealed class CatalogItemRow
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public long PriceTicks { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
