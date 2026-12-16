using System.Net;
using System.Text.RegularExpressions;
using Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace E2ETests;

// Route-level assertions for the two Razor screens. Each case renders the
// real page through the real composition root and asserts visible state,
// focus wiring, side-effect counts, and structural accessibility facts.
// Tags UI1-UI10 mirror the interaction transition script; tags A11Y1-A11Y6
// mirror the accessibility task transcript. Full keyboard/screen-reader
// transcripts land in Step 7 evidence; these cases pin the routes they run on.
public sealed class CatalogRouteCoverageTests
{
    private static async Task<(string Antiforgery, string Key)> GetFormSecretsAsync(HttpClient client)
    {
        var html = await client.GetStringAsync("/catalog/new");
        var token = Regex.Match(html, "__RequestVerificationToken\".*?value=\"([^\"]+)\"", RegexOptions.Singleline).Groups[1].Value;
        var key = Regex.Match(html, "name=\"IdempotencyKey\".*?value=\"([^\"]+)\"", RegexOptions.Singleline).Groups[1].Value;
        return (WebUtility.HtmlDecode(token), key);
    }

    private static FormUrlEncodedContent FormBody(string antiforgery, string key, string name, string priceTicks) =>
        new(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", antiforgery),
            new KeyValuePair<string, string>("IdempotencyKey", key),
            new KeyValuePair<string, string>("Name", name),
            new KeyValuePair<string, string>("PriceTicks", priceTicks),
        });

    private static async Task PostSeedAsync(HttpClient client, string name, long priceTicks)
    {
        var payload = System.Text.Json.JsonSerializer.Serialize(new { name, priceTicks });
        using var response = await client.PostAsync("/items", E2EHelpers.JsonBody(payload));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // UI1: ready list renders every seeded row in the table. Contract rev
    // 0.1.0 defines listItems as unpaginated with no query params, so the
    // route renders the full table; filtering search lands with a later
    // contract revision.
    [Fact]
    public async Task UI1_ReadyList_RendersFullTableWithBothRows()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            await PostSeedAsync(client, "Atlas", 10);
            await PostSeedAsync(client, "Beacon", 20);

            var html = await client.GetStringAsync("/catalog");
            Assert.Contains("<td>Atlas</td>", html, StringComparison.Ordinal);
            Assert.Contains("<td>Beacon</td>", html, StringComparison.Ordinal);
            Assert.Contains("<table>", html, StringComparison.Ordinal);
            Assert.Equal(2, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // UI2: empty catalog renders the empty state with a reachable New item
    // action and zero writes.
    [Fact]
    public async Task UI2_EmptyList_ShowsEmptyStateWithNewItemAction()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            var html = await client.GetStringAsync("/catalog");
            Assert.Contains("No items yet", html, StringComparison.Ordinal);
            Assert.Contains("href=\"/catalog/new\"", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<table>", html, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // UI3: activating New item renders a blank form with the first field
    // ready for entry and zero writes.
    [Fact]
    public async Task UI3_NewItemForm_RendersBlankFormWithFirstFieldEntry()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            var html = await client.GetStringAsync("/catalog/new");
            Assert.Contains("id=\"Name\"", html, StringComparison.Ordinal);
            Assert.Contains("id=\"PriceTicks\"", html, StringComparison.Ordinal);
            Assert.Contains("autofocus", html, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // UI4: submitting a blank name keeps the form editable, shows the error
    // summary plus the inline error, and writes zero rows.
    [Fact]
    public async Task UI4_BlankSubmit_ShowsSummaryWithZeroWrites()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var secrets = await GetFormSecretsAsync(client);

            using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, string.Empty, "30"));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("id=\"error-summary\"", html, StringComparison.Ordinal);
            Assert.Contains("role=\"alert\"", html, StringComparison.Ordinal);
            Assert.Contains("id=\"Name-error\"", html, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // UI5: the summary link targets the offending field, which is present
    // with the same id.
    [Fact]
    public async Task UI5_SummaryLink_TargetsNameField()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var secrets = await GetFormSecretsAsync(client);

            using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, string.Empty, "30"));
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("href=\"#Name\"", html, StringComparison.Ordinal);
            Assert.Contains("id=\"Name\"", html, StringComparison.Ordinal);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // UI6: submitting the same guarded form twice saves exactly one row:
    // the first post redirects with the created marker, the duplicate
    // redirects to the plain list.
    [Fact]
    public async Task UI6_DuplicateSubmit_SavesExactlyOneRow()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            var secrets = await GetFormSecretsAsync(client);

            using var first = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, "Cypress", "30"));
            Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
            var firstLocation = first.Headers.Location?.ToString();
            Assert.NotNull(firstLocation);
            Assert.Contains("created=", firstLocation, StringComparison.Ordinal);

            using var second = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, "Cypress", "30"));
            Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);
            var secondLocation = second.Headers.Location?.ToString();
            Assert.NotNull(secondLocation);
            Assert.DoesNotContain("created=", secondLocation, StringComparison.Ordinal);

            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // UI7: a valid save redirects to the list with a one-time confirmation
    // and exactly one saved row.
    [Fact]
    public async Task UI7_ValidSave_RedirectsWithConfirmationAndOneRow()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            var secrets = await GetFormSecretsAsync(client);

            using var saved = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, "Cypress", "30"));
            Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
            var location = saved.Headers.Location?.ToString();
            Assert.NotNull(location);

            var landing = await client.GetStringAsync(location);
            Assert.Contains("role=\"status\"", landing, StringComparison.Ordinal);
            Assert.Contains("created.", landing, StringComparison.Ordinal);
            Assert.Equal(1, E2EHelpers.CountOccurrences(landing, "Cypress"));
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // UI8: a rejected save keeps the typed name editable in place with the
    // inline price error and writes zero rows, so correction can proceed.
    [Fact]
    public async Task UI8_RejectedSave_RetainsInputWithInlineErrorAndZeroRows()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var secrets = await GetFormSecretsAsync(client);

            using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, "Cypress", "-5"));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("id=\"error-summary\"", html, StringComparison.Ordinal);
            Assert.Contains("id=\"PriceTicks-error\"", html, StringComparison.Ordinal);
            Assert.Contains("value=\"Cypress\"", html, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // UI9: cancelling returns to the unchanged list with zero writes.
    [Fact]
    public async Task UI9_Cancel_ReturnsToUnchangedListWithZeroWrites()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            var form = await client.GetStringAsync("/catalog/new");
            Assert.Contains("href=\"/catalog\"", form, StringComparison.Ordinal);
            Assert.Contains(">Cancel<", form, StringComparison.Ordinal);

            var list = await client.GetStringAsync("/catalog");
            Assert.Contains("No items yet", list, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // UI10: navigating away mid-save cancels with no late duplicate: a
    // cancelled post writes nothing.
    [Fact]
    public async Task UI10_CancelledSave_WritesNothing()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var secrets = await GetFormSecretsAsync(client);

            using var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, "Cypress", "30"), cancelled.Token));
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // A11Y1: document language, title, single top heading, skip link, and
    // zero external references (all assets local or inline, no CDN).
    [Fact]
    public async Task A11Y1_DocumentStructure_LanguageTitleHeadingSkipLinkNoExternalRefs()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            var html = await client.GetStringAsync("/catalog");
            Assert.Contains("<html lang=\"en\">", html, StringComparison.Ordinal);
            Assert.Contains("<title>Catalog - Catalog</title>", html, StringComparison.Ordinal);
            Assert.Equal(1, E2EHelpers.CountOccurrences(html, "<h1"));
            Assert.Contains("href=\"#main\"", html, StringComparison.Ordinal);
            Assert.DoesNotContain("cdn", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("http", html, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // A11Y2: every form control carries an associated label.
    [Fact]
    public async Task A11Y2_FormControls_EveryInputHasAssociatedLabel()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            var html = await client.GetStringAsync("/catalog/new");
            Assert.Contains("for=\"Name\"", html, StringComparison.Ordinal);
            Assert.Contains("for=\"PriceTicks\"", html, StringComparison.Ordinal);
            Assert.Contains("id=\"save-button\"", html, StringComparison.Ordinal);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // A11Y3: invalid submit exposes the error summary for focus, marks the
    // field invalid, and links the message to the field.
    [Fact]
    public async Task A11Y3_ErrorIdentification_SummaryFocusableFieldLinked()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var secrets = await GetFormSecretsAsync(client);

            using var response = await client.PostAsync("/catalog/new", FormBody(secrets.Antiforgery, secrets.Key, string.Empty, "30"));
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("tabindex=\"-1\"", html, StringComparison.Ordinal);
            Assert.Contains("aria-invalid=\"true\"", html, StringComparison.Ordinal);
            Assert.Contains("aria-describedby=\"Name-hint Name-error\"", html, StringComparison.Ordinal);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // A11Y4: correcting the form clears the stale error: the landing list
    // shows the one-time success announcement and no error summary.
    [Fact]
    public async Task A11Y4_CorrectionClearsError_SuccessAnnouncedOnce()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            var badSecrets = await GetFormSecretsAsync(client);
            using var rejected = await client.PostAsync("/catalog/new", FormBody(badSecrets.Antiforgery, badSecrets.Key, string.Empty, "30"));
            Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);

            var goodSecrets = await GetFormSecretsAsync(client);
            using var saved = await client.PostAsync("/catalog/new", FormBody(goodSecrets.Antiforgery, goodSecrets.Key, "Cypress", "30"));
            Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);

            var landing = await client.GetStringAsync(saved.Headers.Location?.ToString());
            Assert.DoesNotContain("id=\"error-summary\"", landing, StringComparison.Ordinal);
            Assert.Equal(1, E2EHelpers.CountOccurrences(landing, "role=\"status\""));
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // A11Y5: a failed list load announces the failure once with a
    // keyboard-reachable retry; after operator recovery (a fresh host on
    // the cleaned path) the same route lists the catalog again. The fault
    // is a corrupted store file: every fresh store open fails, which is
    // the honest in-process read fault (POSIX locks do not exclude
    // same-process connections, so a lock cannot fail reads in-process).
    [Fact]
    public async Task A11Y5_LoadFailure_AnnouncedOnceWithRetryThenRecovers()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using (var factory = new CatalogWebFactory(dbPath))
            {
                var client = factory.CreateClient();
                await PostSeedAsync(client, "Atlas", 10);
                var control = await client.GetStringAsync("/catalog");
                Assert.Contains("<td>Atlas</td>", control, StringComparison.Ordinal);

                File.WriteAllBytes(dbPath, "not a sqlite database file"u8.ToArray());

                var failed = await client.GetStringAsync("/catalog");
                Assert.Contains("role=\"alert\"", failed, StringComparison.Ordinal);
                Assert.Contains(">Retry<", failed, StringComparison.Ordinal);
            }

            CatalogWebFactory.DeleteDb(dbPath);
            using (var factory = new CatalogWebFactory(dbPath))
            {
                var client = factory.CreateClient();
                var recovered = await client.GetStringAsync("/catalog");
                Assert.Contains("No items yet", recovered, StringComparison.Ordinal);
                await PostSeedAsync(client, "Atlas", 10);
                var relisted = await client.GetStringAsync("/catalog");
                Assert.Contains("<td>Atlas</td>", relisted, StringComparison.Ordinal);
                Assert.Equal(1, factory.CountRows());
            }
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // A11Y6: status is perceivable without color: the health badge pairs its
    // icon with visible text, the icon is hidden from assistive tech, and
    // the inline stylesheet carries the visible-focus ring, 44px targets,
    // and the reduced-motion guard.
    [Fact]
    public async Task A11Y6_StatusNotColorOnly_BadgeTextFocusTargetsMotionGuard()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            var html = await client.GetStringAsync("/catalog");
            Assert.Contains("Service status: OK", html, StringComparison.Ordinal);
            Assert.Contains("aria-hidden=\"true\"", html, StringComparison.Ordinal);
            Assert.DoesNotContain("emoji", html, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("focus-visible", html, StringComparison.Ordinal);
            Assert.Contains("44px", html, StringComparison.Ordinal);
            Assert.Contains("prefers-reduced-motion", html, StringComparison.Ordinal);
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }
}
