namespace Domain;

// Outcome of catalog-item validation. Explicit union: valid or rejected, never a flag.
public abstract record CatalogItemResult
{
    public sealed record Created(CatalogItem Item) : CatalogItemResult;

    public sealed record Rejected(ValidationError Error) : CatalogItemResult;
}
