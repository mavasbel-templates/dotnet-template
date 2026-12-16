using System.Globalization;

namespace Domain;

// One sellable catalog entry with an integer-tick price.
// Id is store-assigned: 0 means "not yet stored" (see Create).
public sealed record CatalogItem(int Id, string Name, long PriceTicks, DateTimeOffset CreatedAt)
{
    private const int MaxNameLength = 200;

    // Validates raw candidate values (name, ticks, unparsed created-at instant).
    // Never throws on invalid input: every failing field is reported together.
    public static CatalogItemResult Create(string name, long priceTicks, string createdAtRaw, DateTimeOffset now)
    {
        if (name is null)
        {
            return new CatalogItemResult.Rejected(new ValidationError([new FieldError("Name", "empty")]));
        }

        var errors = new List<FieldError>();
        AddNameErrors(errors, name);
        AddPriceErrors(errors, priceTicks);
        if (!DateTimeOffset.TryParse(createdAtRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var createdAt))
        {
            errors.Add(new FieldError("CreatedAt", "invalid"));
        }
        else if (createdAt > now)
        {
            errors.Add(new FieldError("CreatedAt", "future"));
        }

        if (errors.Count > 0)
        {
            return new CatalogItemResult.Rejected(new ValidationError(errors));
        }

        return new CatalogItemResult.Created(new CatalogItem(0, name, priceTicks, createdAt));
    }

    // Validates already-typed candidate values. Used for stored rows, where no
    // parsing is needed and no string formatting may intervene.
    public static CatalogItemResult Create(string name, long priceTicks, DateTimeOffset createdAt, DateTimeOffset now)
    {
        if (name is null)
        {
            return new CatalogItemResult.Rejected(new ValidationError([new FieldError("Name", "empty")]));
        }

        var errors = new List<FieldError>();
        AddNameErrors(errors, name);
        AddPriceErrors(errors, priceTicks);
        if (createdAt > now)
        {
            errors.Add(new FieldError("CreatedAt", "future"));
        }

        if (errors.Count > 0)
        {
            return new CatalogItemResult.Rejected(new ValidationError(errors));
        }

        return new CatalogItemResult.Created(new CatalogItem(0, name, priceTicks, createdAt));
    }

    private static void AddNameErrors(List<FieldError> errors, string name)
    {
        if (name.Length == 0)
        {
            errors.Add(new FieldError("Name", "empty"));
        }
        else if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add(new FieldError("Name", "blank"));
        }
        else if (name.Length > MaxNameLength)
        {
            errors.Add(new FieldError("Name", "too-long"));
        }
    }

    private static void AddPriceErrors(List<FieldError> errors, long priceTicks)
    {
        if (priceTicks < 0)
        {
            errors.Add(new FieldError("PriceTicks", "negative"));
        }
    }
}
