namespace Domain;

// All field failures of one rejected candidate. Always carries at least one entry.
public sealed record ValidationError(IReadOnlyList<FieldError> Errors);
