using Domain;

namespace Application;

// UC-2: validates the request, stamps CreatedAt, and stores the item.
// Invalid input never reaches the store. Store faults map to StoreFailed;
// cancellation propagates as OperationCanceledException.
public sealed class CreateItem
{
    private readonly ICatalogStore _store;
    private readonly CreateItemRequestValidator _validator = new();

    public CreateItem(ICatalogStore store)
    {
        _store = store;
    }

    public async Task<CreateItemResult> ExecuteAsync(CreateItemRequest request, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .Select(failure => new FieldError(failure.PropertyName, failure.ErrorCode))
                .ToList();
            return new CreateItemResult.Rejected(new ValidationError(errors));
        }

        var candidate = new CatalogItem(0, request.Name, request.PriceTicks, now);
        CatalogItem stored;
        try
        {
            stored = await _store.AddAsync(candidate, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new CreateItemResult.StoreFailed(new DependencyError(ex.Message));
        }

        return new CreateItemResult.Created(stored);
    }
}

// Outcome of UC-2. Explicit union: created, rejected, or store failed.
public abstract record CreateItemResult
{
    public sealed record Created(CatalogItem Item) : CreateItemResult;

    public sealed record Rejected(ValidationError Error) : CreateItemResult;

    public sealed record StoreFailed(DependencyError Error) : CreateItemResult;
}
