using Domain;

namespace Application;

// UC-1: lists every stored item in Id-ascending order. Rows that violate the
// domain rules fail the whole listing with StoreFailed (dependency-data
// error). Store faults map to StoreFailed; cancellation propagates as
// OperationCanceledException.
public sealed class ListItems
{
    private readonly ICatalogStore _store;

    public ListItems(ICatalogStore store)
    {
        _store = store;
    }

    public async Task<ListItemsResult> ExecuteAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        IReadOnlyList<CatalogItem> rows;
        try
        {
            rows = await _store.ListAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new ListItemsResult.StoreFailed(new DependencyError(ex.Message));
        }

        var valid = new List<CatalogItem>();
        foreach (var row in rows)
        {
            var outcome = CatalogItem.Create(row.Name, row.PriceTicks, row.CreatedAt, now);
            if (outcome is CatalogItemResult.Rejected rejected)
            {
                return new ListItemsResult.StoreFailed(DependencyError.FromValidation(rejected.Error));
            }

            valid.Add(row);
        }

        return new ListItemsResult.Listed(valid.OrderBy(static item => item.Id).ToList());
    }
}

// Outcome of UC-1. Explicit union: listed or store failed.
public abstract record ListItemsResult
{
    public sealed record Listed(IReadOnlyList<CatalogItem> Items) : ListItemsResult;

    public sealed record StoreFailed(DependencyError Error) : ListItemsResult;
}
