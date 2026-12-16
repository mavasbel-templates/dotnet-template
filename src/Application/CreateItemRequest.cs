namespace Application;

// Visitor-supplied values for UC-2 (create item). CreatedAt is not supplied:
// the use case stamps the caller-provided instant.
public sealed record CreateItemRequest(string Name, long PriceTicks);
