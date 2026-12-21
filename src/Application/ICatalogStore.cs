using Domain;

namespace Application;

// Outbound persistence port: persisted catalog reads and writes over the
// CatalogItem abstraction record. Implemented by the Infrastructure adapter;
// faked in component/unit tests. Every method observes its token and surfaces
// store faults as exceptions for the use case to map.
public interface ICatalogStore
{
    Task<IReadOnlyList<CatalogItem>> ListAsync(CancellationToken cancellationToken);

    Task<StoreGetResult> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<CatalogItem> AddAsync(CatalogItem item, CancellationToken cancellationToken);
}

// Outcome of one store lookup. Explicit union: found or missing, never null.
public abstract record StoreGetResult
{
    public sealed record Found(CatalogItem Item) : StoreGetResult;

    public sealed record Missing(int Id) : StoreGetResult;
}
