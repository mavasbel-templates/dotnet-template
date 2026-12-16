using Application;
using Domain;

namespace UnitTests;

// In-memory ICatalogStore for unit tests. Records completed calls, assigns
// store ids from 1, and observes cancellation like a real store would.
internal sealed class FakeCatalogStore : ICatalogStore
{
    private readonly List<CatalogItem> _rows = new();
    private int _nextId = 1;

    public List<CatalogItem> AddedInputs { get; } = new();

    public int ListCalls { get; private set; }

    public int GetCalls { get; private set; }

    public int CompletedAdds { get; private set; }

    public bool ThrowOnList { get; set; }

    public bool ThrowOnGet { get; set; }

    public bool ThrowOnAdd { get; set; }

    public Exception Failure { get; set; } = new InvalidOperationException("store down");

    public void Seed(params CatalogItem[] rows)
    {
        _rows.AddRange(rows);
    }

    public Task<IReadOnlyList<CatalogItem>> ListAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ListCalls++;
        if (ThrowOnList)
        {
            throw Failure;
        }

        return Task.FromResult<IReadOnlyList<CatalogItem>>(_rows.ToList());
    }

    public Task<StoreGetResult> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        GetCalls++;
        if (ThrowOnGet)
        {
            throw Failure;
        }

        var row = _rows.FirstOrDefault(item => item.Id == id);
        return Task.FromResult<StoreGetResult>(
            row is null ? new StoreGetResult.Missing(id) : new StoreGetResult.Found(row));
    }

    public Task<CatalogItem> AddAsync(CatalogItem item, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (ThrowOnAdd)
        {
            throw Failure;
        }

        AddedInputs.Add(item);
        var stored = item with { Id = _nextId++ };
        _rows.Add(stored);
        CompletedAdds++;
        return Task.FromResult(stored);
    }
}
