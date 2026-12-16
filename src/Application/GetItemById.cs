using Domain;

namespace Application;

// UC-3: reads one item by id. Unknown ids map to Missing. A stored row that
// violates the domain rules maps to StoreFailed (dependency-data error), never
// to a fabricated item. Store faults map to StoreFailed; cancellation
// propagates as OperationCanceledException.
public sealed class GetItemById
{
    private readonly ICatalogStore _store;

    public GetItemById(ICatalogStore store)
    {
        _store = store;
    }

    public async Task<GetItemResult> ExecuteAsync(int id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        StoreGetResult fetched;
        try
        {
            fetched = await _store.GetByIdAsync(id, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new GetItemResult.StoreFailed(new DependencyError(ex.Message));
        }

        if (fetched is StoreGetResult.Found found)
        {
            return CheckRow(found.Item, now);
        }

        return new GetItemResult.Missing(new NotFound(id));
    }

    private static GetItemResult CheckRow(CatalogItem row, DateTimeOffset now)
    {
        var outcome = CatalogItem.Create(row.Name, row.PriceTicks, row.CreatedAt, now);
        if (outcome is CatalogItemResult.Rejected rejected)
        {
            return new GetItemResult.StoreFailed(DependencyError.FromValidation(rejected.Error));
        }

        return new GetItemResult.Found(row);
    }
}

// Outcome of UC-3. Explicit union: found, missing, or store failed.
public abstract record GetItemResult
{
    public sealed record Found(CatalogItem Item) : GetItemResult;

    public sealed record Missing(NotFound Error) : GetItemResult;

    public sealed record StoreFailed(DependencyError Error) : GetItemResult;
}
