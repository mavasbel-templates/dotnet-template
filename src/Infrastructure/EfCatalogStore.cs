using Application;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// Outbound adapter: ICatalogStore over EF Core SQLite. Every method observes
// its CancellationToken and passes it to EF Core, so cancellation surfaces
// as OperationCanceledException for the use case to propagate.
// Store faults (constraint violations, I/O errors, lock timeouts) propagate
// as exceptions; the use case maps them to the DependencyError contract
// (StoreFailed). Malformed stored rows pass through unmapped and unfiltered:
// the use case revalidates every row and reports dependency-data errors.
// The adapter never fabricates, filters, or repairs items.
public sealed class EfCatalogStore : ICatalogStore
{
    private readonly CatalogDbContext _db;

    public EfCatalogStore(CatalogDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CatalogItem>> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await _db.CatalogItems
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return rows.Select(ToDomain).ToList();
    }

    public async Task<StoreGetResult> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var row = await _db.CatalogItems
            .AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        return row is null
            ? new StoreGetResult.Missing(id)
            : new StoreGetResult.Found(ToDomain(row));
    }

    public async Task<CatalogItem> AddAsync(CatalogItem item, CancellationToken cancellationToken)
    {
        var row = new CatalogItemRow
        {
            Name = item.Name,
            PriceTicks = item.PriceTicks,
            CreatedAt = item.CreatedAt,
        };
        _db.CatalogItems.Add(row);
        await _db.SaveChangesAsync(cancellationToken);
        return item with { Id = row.Id };
    }

    private static CatalogItem ToDomain(CatalogItemRow row) =>
        new(row.Id, row.Name, row.PriceTicks, row.CreatedAt);
}
