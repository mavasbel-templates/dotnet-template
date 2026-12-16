namespace Domain;

// One named field failure. Field matches the data-model attribute (Name,
// PriceTicks, CreatedAt); Code is the stable rule id asserted by unit tests.
public sealed record FieldError(string Field, string Code);
