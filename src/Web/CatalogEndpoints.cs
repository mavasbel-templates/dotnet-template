using System.Globalization;
using System.Text.Json;
using Application;
using Domain;

namespace Web;

// Minimal-API inbound adapter for the catalog contract (openapi rev 0.1.0:
// listItems, createItem, getItem, health). Anonymous API, no authentication.
// Error shape is always {"code","message"}: validation problems -> 400,
// unknown id -> 404, store failure -> 503. An unlisted media type -> 415.
public static class CatalogEndpoints
{
    private static readonly string[] AllowedFields = ["name", "priceTicks"];

    public static void MapCatalogApi(WebApplication app)
    {
        app.MapGet("/health", () => Results.Json(new { status = "ok" }));

        app.MapGet("/items", async (ListItems listItems, CancellationToken cancellationToken) =>
        {
            var result = await listItems.ExecuteAsync(DateTimeOffset.UtcNow, cancellationToken);
            if (result is ListItemsResult.Listed listed)
            {
                return Results.Json(listed.Items.Select(ToContract).ToList());
            }

            return StoreFailure();
        });

        app.MapPost("/items", async (HttpRequest request, CreateItem createItem, CancellationToken cancellationToken) =>
        {
            if (!IsJson(request))
            {
                return Error("unsupported-media-type", "Content-Type must be application/json.", StatusCodes.Status415UnsupportedMediaType);
            }

            var document = await TryReadJsonAsync(request, cancellationToken);
            if (document is null)
            {
                return Error("malformed-json", "Request body must be a JSON object.", StatusCodes.Status400BadRequest);
            }

            using (document)
            {
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    return Error("malformed-json", "Request body must be a JSON object.", StatusCodes.Status400BadRequest);
                }

                foreach (var property in root.EnumerateObject())
                {
                    if (!AllowedFields.Contains(property.Name, StringComparer.Ordinal))
                    {
                        return Error("unexpected-field", $"Unexpected field: {property.Name}.", StatusCodes.Status400BadRequest);
                    }
                }

                if (!root.TryGetProperty("name", out var nameElement) || nameElement.ValueKind != JsonValueKind.String)
                {
                    return Error("missing-field", "Field name is required and must be a string.", StatusCodes.Status400BadRequest);
                }

                if (!root.TryGetProperty("priceTicks", out var priceElement) || priceElement.ValueKind != JsonValueKind.Number)
                {
                    return Error("missing-field", "Field priceTicks is required and must be a number.", StatusCodes.Status400BadRequest);
                }

                if (!priceElement.TryGetInt64(out var priceTicks))
                {
                    return Error("invalid-type", "Field priceTicks must be a whole number.", StatusCodes.Status400BadRequest);
                }

                // Proven non-null: the ValueKind check above guarantees a JSON
                // string, and GetString never returns null for one. The
                // explicit null guard that stood here was dead code.
                var name = nameElement.GetString()!;

                var result = await createItem.ExecuteAsync(new CreateItemRequest(name, priceTicks), DateTimeOffset.UtcNow, cancellationToken);
                if (result is CreateItemResult.Created created)
                {
                    return Results.Created($"/items/{created.Item.Id}", ToContract(created.Item));
                }

                if (result is CreateItemResult.Rejected rejected)
                {
                    var detail = string.Join("; ", rejected.Error.Errors.Select(error => $"{error.Field}:{error.Code}"));
                    return Error("validation-failed", detail, StatusCodes.Status400BadRequest);
                }

                return StoreFailure();
            }
        });

        app.MapGet("/items/{id}", async (string id, GetItemById getItem, CancellationToken cancellationToken) =>
        {
            if (!int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) || parsed < 1)
            {
                return Error("invalid-id", "Field id must be an integer of 1 or more.", StatusCodes.Status400BadRequest);
            }

            var result = await getItem.ExecuteAsync(parsed, DateTimeOffset.UtcNow, cancellationToken);
            if (result is GetItemResult.Found found)
            {
                return Results.Json(ToContract(found.Item));
            }

            if (result is GetItemResult.Missing missing)
            {
                return Error("item-not-found", $"No catalog item with id {missing.Error.Id}.", StatusCodes.Status404NotFound);
            }

            return StoreFailure();
        });
    }

    private static bool IsJson(HttpRequest request)
    {
        var contentType = request.ContentType;
        if (string.IsNullOrWhiteSpace(contentType))
        {
            return false;
        }

        var mediaType = contentType.Split(';', 2)[0].Trim();
        return mediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<JsonDocument?> TryReadJsonAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        string raw;
        using (var reader = new StreamReader(request.Body))
        {
            raw = await reader.ReadToEndAsync(cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        try
        {
            return JsonDocument.Parse(raw);
        }
        // Stryker disable once Block : equivalent. Emptying this catch block
        // makes Stryker append `return default;` (null for JsonDocument?) to
        // the method, which is exactly what the block returns.
        catch (JsonException)
        {
            return null;
        }
    }

    private static object ToContract(CatalogItem item) =>
        new { id = item.Id, name = item.Name, priceTicks = item.PriceTicks, createdAt = item.CreatedAt };

    private static IResult StoreFailure() =>
        Error("store-unavailable", "The catalog store is unavailable.", StatusCodes.Status503ServiceUnavailable);

    private static IResult Error(string code, string message, int statusCode) =>
        Results.Json(new { code, message }, statusCode: statusCode);
}
