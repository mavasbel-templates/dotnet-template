using System.Net;
using System.Text;
using System.Text.Json;

namespace E2ETests;

// Wire conformance against contract revision 0.1.0 (listItems, createItem,
// getItem, health). API1-API12 cover the matrix rows, API13 the method
// companion, API14 the five-seed traversal. Pagination stays N/A per the
// contract: the list is an unpaginated id-ordered array. The API is
// anonymous, so no 401 cases exist.
public sealed class CatalogApiConformanceTests
{
    private static async Task<HttpResponseMessage> PostRawAsync(HttpClient client, string body, string mediaType = "application/json")
    {
        return await client.PostAsync("/items", new StringContent(body, Encoding.UTF8, mediaType));
    }

    private static void AssertCatalogItem(JsonElement element, int id, string name, long priceTicks)
    {
        Assert.Equal(id, element.GetProperty("id").GetInt32());
        Assert.Equal(name, element.GetProperty("name").GetString());
        Assert.Equal(priceTicks, element.GetProperty("priceTicks").GetInt64());
        Assert.True(element.TryGetProperty("createdAt", out var created));
        Assert.True(DateTimeOffset.TryParse(created.GetString(), out _));
    }

    // API1: valid create returns 201 with Location and the exact schema; one
    // owned row holds the posted fields.
    [Fact]
    public async Task API1_ValidCreate_Returns201WithLocationAndOneRow()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            using var response = await PostRawAsync(client, """{"name":"saw","priceTicks":250}""");
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var location = response.Headers.Location?.ToString();
            Assert.NotNull(location);
            Assert.StartsWith("/items/", location, StringComparison.Ordinal);
            var body = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(body);
            AssertCatalogItem(document.RootElement, 1, "saw", 250);
            Assert.Equal($"/items/1", location, StringComparer.Ordinal);
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API2: blank name returns 400 naming name; zero rows.
    [Fact]
    public async Task API2_BlankName_Returns400NamingNameWithZeroRows()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            using var response = await PostRawAsync(client, """{"name":"","priceTicks":250}""");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            E2EHelpers.AssertErrorShape(body, "validation-failed");
            Assert.Contains("Name", body, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API3: name over 200 chars returns 400 naming name; zero rows.
    [Fact]
    public async Task API3_NameTooLong_Returns400NamingNameWithZeroRows()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var longName = new string('n', 201);

            using var response = await PostRawAsync(client, JsonSerializer.Serialize(new { name = longName, priceTicks = 1L }));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            E2EHelpers.AssertErrorShape(body, "validation-failed");
            Assert.Contains("Name", body, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API4: negative priceTicks returns 400 naming priceTicks; zero rows.
    [Fact]
    public async Task API4_NegativePrice_Returns400NamingPriceTicksWithZeroRows()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            using var response = await PostRawAsync(client, """{"name":"saw","priceTicks":-1}""");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            E2EHelpers.AssertErrorShape(body, "validation-failed");
            Assert.Contains("PriceTicks", body, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API5: extra JSON field returns 400 (additionalProperties false); zero rows.
    [Fact]
    public async Task API5_ExtraField_Returns400WithZeroRows()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            using var response = await PostRawAsync(client, """{"name":"saw","priceTicks":250,"color":"red"}""");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            E2EHelpers.AssertErrorShape(await response.Content.ReadAsStringAsync(), "unexpected-field");
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API6: malformed JSON returns 400; a tampered priceTicks type (string)
    // is rejected too, proving the assertion detects rather than observes.
    [Fact]
    public async Task API6_MalformedJson_Returns400WithZeroRows()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            using var malformed = await PostRawAsync(client, """{"name":"saw","priceTicks":}""");
            Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
            E2EHelpers.AssertErrorShape(await malformed.Content.ReadAsStringAsync(), "malformed-json");

            using var tampered = await PostRawAsync(client, """{"name":"saw","priceTicks":"250"}""");
            Assert.Equal(HttpStatusCode.BadRequest, tampered.StatusCode);

            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API7: unsupported media type text/plain is rejected with 415 per the
    // bound framework mapping; zero rows.
    [Fact]
    public async Task API7_TextPlain_Returns415WithZeroRows()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            using var response = await PostRawAsync(client, """{"name":"saw","priceTicks":250}""", "text/plain");
            Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
            E2EHelpers.AssertErrorShape(await response.Content.ReadAsStringAsync(), "unsupported-media-type");
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API8: get existing returns 200 with the exact schema and field names;
    // the store is unchanged.
    [Fact]
    public async Task API8_GetExisting_Returns200ExactSchemaWithStoreUnchanged()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var created = await PostRawAsync(client, """{"name":"saw","priceTicks":250}""");
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);

            using var response = await client.GetAsync("/items/1");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(body);
            AssertCatalogItem(document.RootElement, 1, "saw", 250);
            var names = document.RootElement.EnumerateObject().Select(property => property.Name).OrderBy(name => name).ToList();
            Assert.Equal(["createdAt", "id", "name", "priceTicks"], names);
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API9: get unknown id returns 404; the store is unchanged.
    [Fact]
    public async Task API9_GetUnknownId_Returns404WithStoreUnchanged()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var created = await PostRawAsync(client, """{"name":"saw","priceTicks":250}""");
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);

            using var response = await client.GetAsync("/items/424242");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            E2EHelpers.AssertErrorShape(await response.Content.ReadAsStringAsync(), "item-not-found");
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API10: get id 0, negative, and non-integer ids return 400; the store
    // is unchanged.
    [Fact]
    public async Task API10_GetInvalidId_Returns400WithStoreUnchanged()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var created = await PostRawAsync(client, """{"name":"saw","priceTicks":250}""");
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);

            foreach (var id in new[] { "0", "-5", "abc" })
            {
                using var response = await client.GetAsync($"/items/{id}");
                Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
                E2EHelpers.AssertErrorShape(await response.Content.ReadAsStringAsync(), "invalid-id");
            }

            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API11: list after seeding three returns 200 with three items in
    // id-ascending order; three owned rows exist.
    [Fact]
    public async Task API11_ListSeededThree_Returns200InIdOrderWithThreeRows()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            foreach (var seed in new[] { ("first", 10L), ("second", 20L), ("third", 30L) })
            {
                using var created = await PostRawAsync(
                    client, JsonSerializer.Serialize(new { name = seed.Item1, priceTicks = seed.Item2 }));
                Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            }

            using var response = await client.GetAsync("/items");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(body);
            var items = document.RootElement.EnumerateArray().ToList();
            Assert.Equal(3, items.Count);
            Assert.Equal([1, 2, 3], items.Select(item => item.GetProperty("id").GetInt32()));
            Assert.Equal(["first", "second", "third"], items.Select(item => item.GetProperty("name").GetString()));
            Assert.Equal(3, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API12: health probe returns 200 {"status":"ok"}; the store and the
    // catalog stay untouched.
    [Fact]
    public async Task API12_Health_Returns200OkWithStoreUntouched()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            using var response = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("""{"status":"ok"}""", await response.Content.ReadAsStringAsync());
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API13: method companion. POST to /health and DELETE to /items are
    // rejected per the contract's allowed-method metadata with zero rows.
    [Fact]
    public async Task API13_DisallowedMethods_RejectedWithZeroRows()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            using var postHealth = await client.PostAsync("/health", E2EHelpers.JsonBody("{}"));
            Assert.Equal(HttpStatusCode.MethodNotAllowed, postHealth.StatusCode);

            using var deleteItems = await client.DeleteAsync("/items");
            Assert.Equal(HttpStatusCode.MethodNotAllowed, deleteItems.StatusCode);

            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // API14: five-seed traversal. Seeds five, compares all five identities
    // in order: no duplicates, no omissions, no foreign rows.
    [Fact]
    public async Task API14_FiveSeedTraversal_ComparesAllFiveIdentitiesInOrder()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            for (var seed = 1; seed <= 5; seed++)
            {
                using var created = await PostRawAsync(
                    client, JsonSerializer.Serialize(new { name = $"item-{seed}", priceTicks = (long)(seed * 10) }));
                Assert.Equal(HttpStatusCode.Created, created.StatusCode);
                Assert.Equal($"/items/{seed}", created.Headers.Location?.ToString());
            }

            using var response = await client.GetAsync("/items");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(body);
            var items = document.RootElement.EnumerateArray().ToList();
            Assert.Equal(5, items.Count);
            Assert.Equal([1, 2, 3, 4, 5], items.Select(item => item.GetProperty("id").GetInt32()));
            Assert.Equal(
                ["item-1", "item-2", "item-3", "item-4", "item-5"],
                items.Select(item => item.GetProperty("name").GetString()));
            Assert.Equal(5, items.Select(item => item.GetProperty("id").GetInt32()).Distinct().Count());
            Assert.Equal(5, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }
}
