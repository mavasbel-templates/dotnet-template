using FluentValidation;

namespace Application;

// Boundary validator for UC-2. Mirrors the canonical Domain rules
// (CatalogItem.Create) with the same field names and rule codes so the use
// case rejects bad input before touching the store. Domain stays the rule
// authority; this validator never invents a rule.
public sealed class CreateItemRequestValidator : AbstractValidator<CreateItemRequest>
{
    public CreateItemRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithErrorCode("empty");
        RuleFor(request => request.Name).MaximumLength(200).WithErrorCode("too-long");
        RuleFor(request => request.PriceTicks).GreaterThanOrEqualTo(0).WithErrorCode("negative");
    }
}
