using Domain;

namespace Application;

// The store failed or returned data that violates the domain rules.
// Reason carries the store message or the first offending field:code pair.
public sealed record DependencyError(string Reason)
{
    // Builds the dependency-data reason from a rejected stored row.
    // The error must carry at least one entry (Domain guarantees this).
    // Stryker disable once all : equivalent through the composition root.
    // No HTTP response or log reads Reason (every StoreFailed maps to the
    // fixed safe message), so emptying the body (Stryker returns null) or the
    // string is unobservable end to end; the unit tier pins the value.
    public static DependencyError FromValidation(ValidationError error)
    {
        var first = error.Errors[0];
        return new DependencyError($"{first.Field}:{first.Code}");
    }
}
