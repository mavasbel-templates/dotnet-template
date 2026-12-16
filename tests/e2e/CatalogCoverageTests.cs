using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace E2ETests;

// Branch-coverage completion for the e2e tier. Each case pins one
// endpoint, page-model, or composition branch that the journey,
// conformance, and route suites leave one-sided. These carry no scenario
// tags on purpose: they are measurement completions for code that only
// exists to defend the boundary, not product scenarios.
public sealed class CatalogCoverageTests
{
    private static StringContent JsonBody(string payload) =>
        new(payload, Encoding.UTF8, "application/json");

    private static string NewDbPath() => CatalogWebFactory.NewDbPath();

    private static async Task PostSeedAsync(HttpClient client, string name, long priceTicks)
    {
        var payload = JsonSerializer.Serialize(new { name, priceTicks });
        using var response = await client.PostAsync("/items", JsonBody(payload));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<(string Antiforgery, string Key)> GetFormSecretsAsync(HttpClient client)
    {
        var html = await client.GetStringAsync("/catalog/new");
        var token = System.Text.RegularExpressions.Regex.Match(html, "__RequestVerificationToken\".*?value=\"([^\"]+)\"", System.Text.RegularExpressions.RegexOptions.Singleline).Groups[1].Value;
        var key = System.Text.RegularExpressions.Regex.Match(html, "name=\"IdempotencyKey\".*?value=\"([^\"]+)\"", System.Text.RegularExpressions.RegexOptions.Singleline).Groups[1].Value;
        return (System.Net.WebUtility.HtmlDecode(token), key);
    }

    private static FormUrlEncodedContent FormBody(string antiforgery, string? key, string name, string priceTicks)
    {
        var pairs = new List<KeyValuePair<string, string>>
        {
            new("__RequestVerificationToken", antiforgery),
            new("Name", name),
            new("PriceTicks", priceTicks),
        };
        if (key is not null)
        {
            pairs.Insert(1, new KeyValuePair<string, string>("IdempotencyKey", key));
        }

        return new FormUrlEncodedContent(pairs);
    }

    // Non-object JSON body is rejected as malformed, never parsed.
    [Fact]
    public async Task PostNonObjectJson_ReturnsMalformedJson()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var response = await client.PostAsync("/items", JsonBody("[1,2]"));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("malformed-json", body, StringComparison.Ordinal);
            Assert.Contains("Request body must be a JSON object.", body, StringComparison.Ordinal);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // Missing name field is reported before any store access.
    [Fact]
    public async Task PostMissingName_ReturnsMissingField()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var response = await client.PostAsync("/items", JsonBody("{\"priceTicks\":5}"));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("missing-field", body, StringComparison.Ordinal);
            Assert.Contains("Field name is required and must be a string.", body, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // An empty object iterates no fields and still reports the missing name.
    [Fact]
    public async Task PostEmptyObject_ReturnsMissingField()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var response = await client.PostAsync("/items", JsonBody("{}"));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("missing-field", body, StringComparison.Ordinal);
            Assert.Contains("Field name is required and must be a string.", body, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // A missing priceTicks field is reported before any store access.
    [Fact]
    public async Task PostMissingPrice_ReturnsMissingField()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var response = await client.PostAsync("/items", JsonBody("{\"name\":\"x\"}"));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("missing-field", body, StringComparison.Ordinal);
            Assert.Contains("Field priceTicks is required and must be a number.", body, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // Fractional numbers are not whole tick counts.
    [Fact]
    public async Task PostFractionalPrice_ReturnsInvalidType()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var response = await client.PostAsync("/items", JsonBody("{\"name\":\"x\",\"priceTicks\":1.5}"));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("invalid-type", body, StringComparison.Ordinal);
            Assert.Contains("Field priceTicks must be a whole number.", body, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // Explicit JSON null is not a usable name.
    [Fact]
    public async Task PostNullName_ReturnsMissingField()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var response = await client.PostAsync("/items", JsonBody("{\"name\":null,\"priceTicks\":5}"));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("missing-field", body, StringComparison.Ordinal);
            Assert.Contains("Field name is required and must be a string.", body, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // Empty body with a JSON content type is malformed, not an empty object.
    [Fact]
    public async Task PostEmptyBody_ReturnsMalformedJson()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var response = await client.PostAsync("/items", JsonBody(string.Empty));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("malformed-json", body, StringComparison.Ordinal);
            Assert.Contains("Request body must be a JSON object.", body, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // No content type at all is not JSON.
    [Fact]
    public async Task PostWithoutContentType_ReturnsUnsupportedMediaType()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var content = new ByteArrayContent([]);
            using var response = await client.PostAsync("/items", content);
            Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("unsupported-media-type", body, StringComparison.Ordinal);
            Assert.Contains("Content-Type must be application/json.", body, StringComparison.Ordinal);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // Zero is parseable but below the id range.
    [Fact]
    public async Task GetZeroId_ReturnsInvalidId()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var response = await client.GetAsync("/items/0");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("invalid-id", body, StringComparison.Ordinal);
            Assert.Contains("Field id must be an integer of 1 or more.", body, StringComparison.Ordinal);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The CATALOG_DB_PATH environment variable selects the store when no
    // Catalog:DbPath setting exists. Saved and restored: sibling suites set
    // Catalog:DbPath explicitly, which takes precedence either way.
    [Fact]
    public async Task EnvVarDbPath_IsHonoredWithoutSetting()
    {
        var dbPath = NewDbPath();
        var previous = Environment.GetEnvironmentVariable("CATALOG_DB_PATH");
        try
        {
            Environment.SetEnvironmentVariable("CATALOG_DB_PATH", dbPath);
            using var factory = new WebApplicationFactory<Program>();
            var client = factory.CreateClient();
            using var health = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);
            await PostSeedAsync(client, "EnvVar", 7);
            Assert.True(File.Exists(dbPath), "env-selected store file must exist");
        }
        finally
        {
            Environment.SetEnvironmentVariable("CATALOG_DB_PATH", previous);
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // With neither setting nor environment variable, the store lives beside
    // the app. The assertion reads the data source of the context the host
    // resolves, not File.Exists: the default path is shared by every test
    // process in this bin directory (Stryker runs several at once), so a
    // file created by another process must not be able to satisfy it.
    [Fact]
    public async Task DefaultDbPath_IsUsedWhenNothingConfigured()
    {
        var defaultPath = Path.Combine(AppContext.BaseDirectory, "catalog.db");
        var previous = Environment.GetEnvironmentVariable("CATALOG_DB_PATH");
        try
        {
            Environment.SetEnvironmentVariable("CATALOG_DB_PATH", null);
            CatalogWebFactory.DeleteDb(defaultPath);
            using var factory = new WebApplicationFactory<Program>();
            var client = factory.CreateClient();
            using var health = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            Assert.Equal(defaultPath, db.Database.GetDbConnection().DataSource);
        }
        finally
        {
            Environment.SetEnvironmentVariable("CATALOG_DB_PATH", previous);
            CatalogWebFactory.DeleteDb(defaultPath);
        }
    }

    // A store that cannot be opened answers 503 on every route without
    // leaking internals: a directory stands in for the database file.
    [Fact]
    public async Task BrokenStore_Answers503OnEveryRoute()
    {
        var dbPath = NewDbPath();
        try
        {
            int seededId;
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            await PostSeedAsync(client, "Atlas", 10);
            seededId = 1;

            // Break the store while the app is up: startup already ran
            // healthy, and every request opens the store fresh.
            CatalogWebFactory.DeleteDb(dbPath);
            Directory.CreateDirectory(dbPath);
            try
            {
                using var get = await client.GetAsync($"/items/{seededId}");
                Assert.Equal(HttpStatusCode.ServiceUnavailable, get.StatusCode);
                Assert.Contains("store-unavailable", await get.Content.ReadAsStringAsync(), StringComparison.Ordinal);
                Assert.Contains("The catalog store is unavailable.", await get.Content.ReadAsStringAsync(), StringComparison.Ordinal);
                using var list = await client.GetAsync("/items");
                Assert.Equal(HttpStatusCode.ServiceUnavailable, list.StatusCode);
                Assert.Contains("The catalog store is unavailable.", await list.Content.ReadAsStringAsync(), StringComparison.Ordinal);
                using var post = await client.PostAsync("/items", JsonBody("{\"name\":\"x\",\"priceTicks\":1}"));
                Assert.Equal(HttpStatusCode.ServiceUnavailable, post.StatusCode);
                var body = await post.Content.ReadAsStringAsync();
                Assert.Contains("store-unavailable", body, StringComparison.Ordinal);
                Assert.Contains("The catalog store is unavailable.", body, StringComparison.Ordinal);
                Assert.DoesNotContain("Sqlite", body, StringComparison.OrdinalIgnoreCase);
            }
            finally
            {
                Directory.Delete(dbPath);
            }
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The Razor form surfaces a store failure as a save error on the page.
    [Fact]
    public async Task BrokenStore_FormPost_ShowsSaveError()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            await PostSeedAsync(client, "Atlas", 10);
            var secrets = await GetFormSecretsAsync(client);

            // Break the store while the app is up: startup already ran
            // healthy, and every request opens the store fresh.
            CatalogWebFactory.DeleteDb(dbPath);
            Directory.CreateDirectory(dbPath);
            try
            {
                using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, "Beacon", "30"));
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var html = await response.Content.ReadAsStringAsync();
                Assert.Contains("id=\"save-error\"", html, StringComparison.Ordinal);
                Assert.Contains("Saving failed. Try again.", html, StringComparison.Ordinal);
                Assert.Contains("href=\"#save-button\"", html, StringComparison.Ordinal);

                // The failed post releases the key: reposting it retries the
                // save instead of redirecting as a duplicate.
                var retrySecrets = await GetFormSecretsAsync(client);
                using var retry = await client.PostAsync("/catalog/new", FormBody(retrySecrets.Antiforgery, secrets.Key, "Beacon", "30"));
                Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
                Assert.Contains("Saving failed. Try again.", await retry.Content.ReadAsStringAsync(), StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(dbPath);
            }
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // A stored row that violates the domain rules answers 503 through the
    // dependency-data path, with the safe message and no stored values.
    [Fact]
    public async Task CorruptRow_GetItem_Returns503WithoutLeak()
    {
        var dbPath = NewDbPath();
        try
        {
            using (var factory = new CatalogWebFactory(dbPath))
            {
                var client = factory.CreateClient();
                await PostSeedAsync(client, "Atlas", 10);
            }

            using (var connection = new SqliteConnection($"Data Source={dbPath}"))
            {
                await connection.OpenAsync();
                using var command = connection.CreateCommand();
                command.CommandText = "PRAGMA ignore_check_constraints=ON; UPDATE CatalogItems SET PriceTicks=-1 WHERE Id=1;";
                await command.ExecuteNonQueryAsync();
            }

            using var readFactory = new CatalogWebFactory(dbPath);
            var readClient = readFactory.CreateClient();
            using var response = await readClient.GetAsync("/items/1");
            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("store-unavailable", body, StringComparison.Ordinal);
            Assert.DoesNotContain("-1", body, StringComparison.Ordinal);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // A corrupt stored row fails the whole list (no partial list): the API
    // answers 503 with the safe message and no stored values, and the
    // catalog page shows its unavailable state.
    [Fact]
    public async Task CorruptRow_List_Returns503AndPageUnavailable()
    {
        var dbPath = NewDbPath();
        try
        {
            using (var factory = new CatalogWebFactory(dbPath))
            {
                var client = factory.CreateClient();
                await PostSeedAsync(client, "Atlas", 10);
                await PostSeedAsync(client, "Beacon", 20);
            }

            using (var connection = new SqliteConnection($"Data Source={dbPath}"))
            {
                await connection.OpenAsync();
                using var command = connection.CreateCommand();
                command.CommandText = "PRAGMA ignore_check_constraints=ON; UPDATE CatalogItems SET PriceTicks=-1 WHERE Id=2;";
                await command.ExecuteNonQueryAsync();
            }

            using var readFactory = new CatalogWebFactory(dbPath);
            var readClient = readFactory.CreateClient();
            using var response = await readClient.GetAsync("/items");
            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("store-unavailable", body, StringComparison.Ordinal);
            Assert.DoesNotContain("Atlas", body, StringComparison.Ordinal);
            Assert.DoesNotContain("-1", body, StringComparison.Ordinal);

            using var page = await readClient.GetAsync("/catalog");
            Assert.Equal(HttpStatusCode.OK, page.StatusCode);
            var html = await page.Content.ReadAsStringAsync();
            Assert.Contains("Catalog unavailable", html, StringComparison.Ordinal);
            Assert.DoesNotContain("Atlas", html, StringComparison.Ordinal);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The form reports a missing price before touching the store.
    [Fact]
    public async Task FormPost_MissingPrice_ShowsPriceError()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var secrets = await GetFormSecretsAsync(client);
            using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, "Cypress", string.Empty));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("Enter a price in ticks.", html, StringComparison.Ordinal);
            Assert.Contains("href=\"#PriceTicks\"", html, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The form reports a non-numeric price before touching the store.
    [Fact]
    public async Task FormPost_NonNumericPrice_ShowsPriceError()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var secrets = await GetFormSecretsAsync(client);
            using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, "Cypress", "abc"));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("Price must be a whole number.", html, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The form reports a negative price before touching the store.
    [Fact]
    public async Task FormPost_NegativePrice_ShowsPriceError()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var secrets = await GetFormSecretsAsync(client);
            using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, "Cypress", "-5"));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("Price must be 0 or more.", html, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The form reports an overlong name before touching the store.
    [Fact]
    public async Task FormPost_TooLongName_ShowsNameError()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var secrets = await GetFormSecretsAsync(client);
            using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, new string('n', 201), "30"));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("Name must be 200 characters or fewer.", html, StringComparison.Ordinal);
            Assert.Contains("href=\"#Name\"", html, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // A blank name never reaches the use case: the framework normalizes a
    // whitespace-only form value to empty (proven by probe: "   " wire value
    // redisplays as value=""), so the form's own empty check rejects it.
    // Pins the rejection message and the zero-write invariant.
    [Fact]
    public async Task FormPost_BlankName_NormalizedToEmptyError()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var secrets = await GetFormSecretsAsync(client);
            using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, "   ", "30"));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("Enter a name.", html, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // A post without an idempotency key skips reservation and release and
    // still validates normally.
    [Fact]
    public async Task FormPost_WithoutIdempotencyKey_SkipsReservation()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var secrets = await GetFormSecretsAsync(client);
            using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, null, string.Empty, "30"));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("Enter a name.", html, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());

            // A missing key is never reserved: a second keyless post still
            // validates instead of redirecting as a duplicate.
            var again = await GetFormSecretsAsync(client);
            using var second = await client.PostAsync("/catalog/new", FormBody(again.Antiforgery, null, string.Empty, "30"));
            Assert.Equal(HttpStatusCode.OK, second.StatusCode);
            Assert.Contains("Enter a name.", await second.Content.ReadAsStringAsync(), StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // An unexpected field is named in the rejection; nothing is stored.
    [Fact]
    public async Task PostUnexpectedField_ReturnsUnexpectedField()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var response = await client.PostAsync("/items", JsonBody("{\"name\":\"x\",\"priceTicks\":1,\"zzz\":2}"));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("unexpected-field", body, StringComparison.Ordinal);
            Assert.Contains("Unexpected field: zzz.", body, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // A use-case rejection through the API names every field and code.
    [Fact]
    public async Task PostValidationFailedDetail_NamesFieldAndCode()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var response = await client.PostAsync("/items", JsonBody("{\"name\":\"\",\"priceTicks\":-1}"));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("validation-failed", body, StringComparison.Ordinal);
            Assert.Contains("Name:empty; PriceTicks:negative", body, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // A well-formed id with no row names the missing id, not internals.
    [Fact]
    public async Task GetMissingId_ReturnsItemNotFound()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            using var response = await client.GetAsync("/items/999");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("item-not-found", body, StringComparison.Ordinal);
            Assert.Contains("No catalog item with id 999.", body, StringComparison.Ordinal);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The composition root replaces the default logging providers with
    // Serilog alone: exactly one provider, and it is Serilog's.
    [Fact]
    public void CompositionRoot_LogsThroughSerilogOnly()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var providers = factory.Services.GetServices<Microsoft.Extensions.Logging.ILoggerProvider>().ToList();
            var provider = Assert.Single(providers);
            Assert.Equal("Serilog.Extensions.Logging.SerilogLoggerProvider", provider.GetType().FullName);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The root path redirects to the catalog list.
    [Fact]
    public async Task RootPath_RedirectsToCatalog()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            using var response = await client.GetAsync("/");
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.EndsWith("/catalog", response.Headers.Location?.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The 200-character boundary is inclusive: exactly 200 succeeds.
    [Fact]
    public async Task FormPost_Exactly200CharName_Succeeds()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            var secrets = await GetFormSecretsAsync(client);
            using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, new string('n', 200), "30"));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The zero boundary is inclusive: a zero price succeeds.
    [Fact]
    public async Task FormPost_ZeroPrice_Succeeds()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            var secrets = await GetFormSecretsAsync(client);
            using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, "Cypress", "0"));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // Both API boundaries at once: a 200-character name at price zero.
    [Fact]
    public async Task ApiPost_BoundaryValues_Succeed()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var payload = JsonSerializer.Serialize(new { name = new string('n', 200), priceTicks = 0 });
            using var response = await client.PostAsync("/items", JsonBody(payload));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // A rejected post releases its key: retrying with the same key
    // revalidates instead of redirecting as a duplicate.
    [Fact]
    public async Task FormPost_InvalidWithKey_ReleasesForRetry()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            var secrets = await GetFormSecretsAsync(client);
            using var first = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, string.Empty, "30"));
            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
            var retrySecrets = await GetFormSecretsAsync(client);
            using var retry = await client.PostAsync("/catalog/new", FormBody(retrySecrets.Antiforgery, secrets.Key, "Cypress", "30"));
            Assert.Equal(HttpStatusCode.Redirect, retry.StatusCode);
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // Two keyless valid posts both succeed: no phantom key is consumed.
    // (A defaulted literal key would make the second replay a duplicate.)
    [Fact]
    public async Task FormPost_KeylessValidTwice_CreatesBoth()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            var firstSecrets = await GetFormSecretsAsync(client);
            using var first = await client.PostAsync("/catalog/new", FormBody(firstSecrets.Antiforgery, null, "Keyless1", "10"));
            Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
            var secondSecrets = await GetFormSecretsAsync(client);
            using var second = await client.PostAsync("/catalog/new", FormBody(secondSecrets.Antiforgery, null, "Keyless2", "20"));
            Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);
            Assert.Equal(2, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The emitted idempotency key is 32 lowercase hex characters (Guid "N").
    [Fact]
    public async Task NewItemForm_Emits32CharHexKey()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var secrets = await GetFormSecretsAsync(client);
            Assert.Matches("^[0-9a-f]{32}$", secrets.Key);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The list is oldest-first: seeding two items pins ascending id order.
    [Fact]
    public async Task ApiList_ReturnsItemsOldestFirst()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            await PostSeedAsync(client, "First", 1);
            await PostSeedAsync(client, "Second", 2);
            using var response = await client.GetAsync("/items");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var names = document.RootElement.EnumerateArray().Select(item => item.GetProperty("name").GetString() ?? string.Empty).ToArray();
            Assert.Equal(["First", "Second"], names);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // The store schema matches the data model exactly: table name, column
    // types and nullability, PK with AUTOINCREMENT, both CHECK constraints.
    [Fact]
    public async Task StoreSchema_MatchesDataModel()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            await PostSeedAsync(client, "Atlas", 10);
            using var connection = new SqliteConnection($"Data Source={dbPath}");
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT sql FROM sqlite_master WHERE name='CatalogItems';";
            var sql = (await command.ExecuteScalarAsync())?.ToString();
            Assert.Contains("\"CatalogItems\"", sql, StringComparison.Ordinal);
            Assert.Contains("\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_CatalogItems\" PRIMARY KEY AUTOINCREMENT", sql, StringComparison.Ordinal);
            Assert.Contains("\"Name\" TEXT NOT NULL", sql, StringComparison.Ordinal);
            Assert.Contains("\"PriceTicks\" INTEGER NOT NULL", sql, StringComparison.Ordinal);
            Assert.Contains("\"CreatedAt\" TEXT NOT NULL", sql, StringComparison.Ordinal);
            Assert.Contains("CONSTRAINT \"CK_CatalogItems_Name_Length\" CHECK (length(Name) BETWEEN 1 AND 200)", sql, StringComparison.Ordinal);
            Assert.Contains("CONSTRAINT \"CK_CatalogItems_PriceTicks_NonNegative\" CHECK (PriceTicks >= 0)", sql, StringComparison.Ordinal);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // CreatedAt is stored as ISO-8601 roundtrip text, not a default format.
    [Fact]
    public async Task StoredCreatedAt_IsIso8601Roundtrip()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            await PostSeedAsync(client, "Atlas", 10);
            using var connection = new SqliteConnection($"Data Source={dbPath}");
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT CreatedAt FROM CatalogItems WHERE Id=1;";
            var raw = (await command.ExecuteScalarAsync())?.ToString();
            Assert.Contains("T", raw, StringComparison.Ordinal);
            var parsed = DateTimeOffset.Parse(raw!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            Assert.True(DateTimeOffset.UtcNow - parsed < TimeSpan.FromMinutes(1), "stored instant must be recent");
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }

    // Entity validation is unreachable through the store: EF Core does not
    // enforce HasMaxLength client-side (proven by probe: the inner failure
    // for a 201-character name is SqliteException CHECK-failed, not an EF
    // validation error), and the domain plus the CHECK constraint reject
    // overlong names first. No entity-validation test exists on purpose.

    // A consumed key redirects replays to the list without creating again.
    [Fact]
    public async Task FormPost_DuplicateKey_RedirectsToList()
    {
        var dbPath = NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            var secrets = await GetFormSecretsAsync(client);
            using var first = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, "Cypress", "30"));
            Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
            var replaySecrets = await GetFormSecretsAsync(client);
            using var replay = await client.PostAsync("/catalog/new", FormBody(replaySecrets.Antiforgery, secrets.Key, "Cypress", "30"));
            Assert.Equal(HttpStatusCode.Redirect, replay.StatusCode);
            Assert.EndsWith("/catalog", replay.Headers.Location?.ToString(), StringComparison.Ordinal);
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
        }
    }
}
