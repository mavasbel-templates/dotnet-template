using System.Net;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace E2ETests;

// UC-1..UC-3 journeys plus the failure campaign, through the real
// composition root and the real SQLite store. Tags E1-E3 cover the use-case
// journeys; E4-E9 cover invalid input, unknown id, the price boundary,
// dependency failure, timeout, and cancellation.
public sealed class CatalogJourneyTests
{
    private static async Task<int> PostItemAsync(HttpClient client, string name, long priceTicks)
    {
        var payload = JsonSerializer.Serialize(new { name, priceTicks });
        using var response = await client.PostAsync("/items", E2EHelpers.JsonBody(payload));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("id").GetInt32();
    }

    // E1: UC-1 list. Seeds Atlas at 10 and Beacon at 20, opens the catalog
    // page, and requires both names exactly once; a reload repeats the rows.
    [Fact]
    public async Task E1_ListSeeded_ShowsBothItemsExactlyOnce()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            await PostItemAsync(client, "Atlas", 10);
            await PostItemAsync(client, "Beacon", 20);

            var first = await client.GetStringAsync("/catalog");
            Assert.Equal(1, E2EHelpers.CountOccurrences(first, "Atlas"));
            Assert.Equal(1, E2EHelpers.CountOccurrences(first, "Beacon"));

            var second = await client.GetStringAsync("/catalog");
            Assert.Equal(1, E2EHelpers.CountOccurrences(second, "Atlas"));
            Assert.Equal(1, E2EHelpers.CountOccurrences(second, "Beacon"));
            Assert.Equal(2, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // E2: UC-2 create. Submits Cypress at 30, requires 201 with a location,
    // follows the location, and requires the list to hold exactly that item.
    // Repeating the identical API post documents the contract policy that
    // API posts are not idempotent: a second row appears.
    [Fact]
    public async Task E2_CreateValid_ReturnsLocationAndListsExactlyOneItem()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var payload = JsonSerializer.Serialize(new { name = "Cypress", priceTicks = 30L });

            using var created = await client.PostAsync("/items", E2EHelpers.JsonBody(payload));
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var location = created.Headers.Location?.ToString();
            Assert.NotNull(location);
            Assert.StartsWith("/items/", location, StringComparison.Ordinal);
            Assert.Equal(1, factory.CountRows());

            var fetched = await client.GetStringAsync(location);
            using var document = JsonDocument.Parse(fetched);
            Assert.Equal("Cypress", document.RootElement.GetProperty("name").GetString());
            Assert.Equal(30L, document.RootElement.GetProperty("priceTicks").GetInt64());

            var list = await client.GetStringAsync("/catalog");
            Assert.Equal(1, E2EHelpers.CountOccurrences(list, "Cypress"));

            using var repeated = await client.PostAsync("/items", E2EHelpers.JsonBody(payload));
            Assert.Equal(HttpStatusCode.Created, repeated.StatusCode);
            Assert.NotEqual(created.Headers.Location?.ToString(), repeated.Headers.Location?.ToString());
            Assert.Equal(2, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // E3: UC-3 get by id. Seeds Atlas, opens the item URL, and requires the
    // stored name and price; a reload repeats the same single item.
    [Fact]
    public async Task E3_GetById_ShowsSeededItemOnEveryLoad()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var id = await PostItemAsync(client, "Atlas", 10);

            var first = await client.GetStringAsync($"/items/{id}");
            using var firstDocument = JsonDocument.Parse(first);
            Assert.Equal("Atlas", firstDocument.RootElement.GetProperty("name").GetString());
            Assert.Equal(10L, firstDocument.RootElement.GetProperty("priceTicks").GetInt64());

            var second = await client.GetStringAsync($"/items/{id}");
            using var secondDocument = JsonDocument.Parse(second);
            Assert.Equal("Atlas", secondDocument.RootElement.GetProperty("name").GetString());
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // E4: invalid input. A blank name is rejected with 400 and writes zero
    // rows; a valid correction then succeeds.
    [Fact]
    public async Task E4_InvalidInput_RejectedWithZeroRowsThenCorrectionSucceeds()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            var bad = JsonSerializer.Serialize(new { name = string.Empty, priceTicks = 30L });
            using var rejected = await client.PostAsync("/items", E2EHelpers.JsonBody(bad));
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
            E2EHelpers.AssertErrorShape(await rejected.Content.ReadAsStringAsync(), "validation-failed");
            Assert.Equal(0, factory.CountRows());

            var id = await PostItemAsync(client, "Cypress", 30);
            Assert.True(id >= 1);
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // E5: unknown id. Opening an id never seeded returns an empty 404 with
    // no item data and writes nothing.
    [Fact]
    public async Task E5_UnknownId_ReturnsEmpty404WithNoItemData()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            await PostItemAsync(client, "Atlas", 10);

            using var response = await client.GetAsync("/items/999971");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            E2EHelpers.AssertErrorShape(body, "item-not-found");
            Assert.DoesNotContain("priceTicks", body, StringComparison.Ordinal);
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // E6: price boundary. Price -1 is rejected naming the price rule with
    // zero rows; the minimum valid price 0 is accepted.
    [Fact]
    public async Task E6_NegativePrice_RejectedThenMinimumPriceAccepted()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();

            var bad = JsonSerializer.Serialize(new { name = "Cypress", priceTicks = -1L });
            using var rejected = await client.PostAsync("/items", E2EHelpers.JsonBody(bad));
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
            var body = await rejected.Content.ReadAsStringAsync();
            E2EHelpers.AssertErrorShape(body, "validation-failed");
            Assert.Contains("PriceTicks", body, StringComparison.Ordinal);
            Assert.Equal(0, factory.CountRows());

            await PostItemAsync(client, "Cypress", 0);
            Assert.Equal(1, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // E7: dependency failure. With the store file deleted mid-run, every
    // fresh store open recreates an empty file with no tables, so creates
    // and reads fail with a controlled 503 carrying only code and message.
    // After operator recovery (a fresh host on the path recreates the
    // schema), the retry succeeds and the list holds exactly the retried
    // item with no duplicates. Pooling is disabled in the composition
    // root, so every open is fresh and the fault is deterministic.
    [Fact]
    public async Task E7_StoreFailure_Controlled503ThenRetrySucceedsWithoutDuplicates()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using (var factory = new CatalogWebFactory(dbPath))
            {
                var client = factory.CreateClient();
                await PostItemAsync(client, "Atlas", 10);
                var control = await client.GetStringAsync("/items");
                Assert.Equal(1, E2EHelpers.CountOccurrences(control, "Atlas"));

                CatalogWebFactory.DeleteDb(dbPath);
                try
                {
                    var payload = JsonSerializer.Serialize(new { name = "Beacon", priceTicks = 20L });
                    using var failed = await client.PostAsync("/items", E2EHelpers.JsonBody(payload));
                    Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
                    var failureBody = await failed.Content.ReadAsStringAsync();
                    E2EHelpers.AssertErrorShape(failureBody, "store-unavailable");
                    Assert.DoesNotContain("stack", failureBody, StringComparison.OrdinalIgnoreCase);

                    using var lockedList = await client.GetAsync("/items");
                    Assert.Equal(HttpStatusCode.ServiceUnavailable, lockedList.StatusCode);
                    E2EHelpers.AssertErrorShape(await lockedList.Content.ReadAsStringAsync(), "store-unavailable");
                }
                finally
                {
                    CatalogWebFactory.DeleteDb(dbPath);
                }
            }

            using (var factory = new CatalogWebFactory(dbPath))
            {
                var client = factory.CreateClient();
                var empty = await client.GetStringAsync("/items");
                Assert.Equal("[]", empty);
                await PostItemAsync(client, "Atlas", 10);
                Assert.Equal(1, factory.CountRows());
                var recovered = await client.GetStringAsync("/items");
                Assert.Equal(1, E2EHelpers.CountOccurrences(recovered, "Atlas"));
            }
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    // E8: timeout. The store is held under an exclusive write lock while
    // requests arrive, so they fail bounded with 503 and change zero rows;
    // after the lock is rolled back the retry returns the exact list and
    // creates exactly one row. POSIX locks do not exclude connections in
    // the same process, so the server runs out-of-process on a loopback
    // port while the test process holds the lock: real inter-process
    // contention through the real entry point and store.
    [Fact]
    public async Task E8_LockedStore_Bounded503ThenRetryChangesExactlyOneRow()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        var port = FreeLoopbackPort();
        var webDll = WebDllPath();
        using var server = StartServer(webDll, dbPath, port);
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
            await WaitForHealthAsync(client);

            var seed = JsonSerializer.Serialize(new { name = "Atlas", priceTicks = 10L });
            using (var seeded = await client.PostAsync("/items", E2EHelpers.JsonBody(seed)))
            {
                Assert.Equal(HttpStatusCode.Created, seeded.StatusCode);
            }

            // Pin rollback-journal mode so the exclusive lock below excludes
            // readers deterministically (WAL snapshots would keep reads
            // available). This is test-environment setup on a run-owned
            // file, not application behavior.
            using (var pin = new SqliteConnection($"Data Source={dbPath}"))
            {
                await pin.OpenAsync();
                using var pragma = pin.CreateCommand();
                pragma.CommandText = "PRAGMA journal_mode=DELETE";
                var mode = (await pragma.ExecuteScalarAsync())?.ToString();
                Assert.Equal("delete", mode, StringComparer.OrdinalIgnoreCase);
            }

            using var holder = new SqliteConnection($"Data Source={dbPath}");
            await holder.OpenAsync();
            using (var begin = holder.CreateCommand())
            {
                begin.CommandText = "BEGIN EXCLUSIVE";
                await begin.ExecuteNonQueryAsync();
            }
            using (var probe = holder.CreateCommand())
            {
                probe.CommandText = "INSERT INTO CatalogItems (Name, PriceTicks, CreatedAt) VALUES ('probe', 1, '2026-12-13T19:00:00+00:00')";
                await probe.ExecuteNonQueryAsync();
            }

            try
            {
                using var backstop = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                using var locked = await client.GetAsync("/items", backstop.Token);
                Assert.Equal(HttpStatusCode.ServiceUnavailable, locked.StatusCode);

                var payload = JsonSerializer.Serialize(new { name = "Beacon", priceTicks = 20L });
                using var blocked = await client.PostAsync("/items", E2EHelpers.JsonBody(payload), backstop.Token);
                Assert.Equal(HttpStatusCode.ServiceUnavailable, blocked.StatusCode);
            }
            finally
            {
                using var rollback = holder.CreateCommand();
                rollback.CommandText = "ROLLBACK";
                await rollback.ExecuteNonQueryAsync();
            }

            Assert.Equal(1, await CountRowsAsync(dbPath));
            var recovered = await client.GetStringAsync("/items");
            Assert.Equal(1, E2EHelpers.CountOccurrences(recovered, "Atlas"));

            var create = JsonSerializer.Serialize(new { name = "Beacon", priceTicks = 20L });
            using (var created = await client.PostAsync("/items", E2EHelpers.JsonBody(create)))
            {
                Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            }

            Assert.Equal(2, await CountRowsAsync(dbPath));
        }
        finally
        {
            StopServer(server);
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }

    private static int FreeLoopbackPort()
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static string WebDllPath()
    {
        return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Web", "bin", "Debug", "net11.0", "Web.dll"));
    }

    private static System.Diagnostics.Process StartServer(string webDll, string dbPath, int port)
    {
        var start = new System.Diagnostics.ProcessStartInfo("dotnet", $"exec \"{webDll}\"")
        {
            WorkingDirectory = Path.GetDirectoryName(webDll),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        start.Environment["CATALOG_DB_PATH"] = dbPath;
        start.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}";
        start.Environment["DOTNET_NOLOGO"] = "1";
        var server = new System.Diagnostics.Process { StartInfo = start, EnableRaisingEvents = true };
        server.OutputDataReceived += (_, _) => { };
        server.ErrorDataReceived += (_, _) => { };
        Assert.True(server.Start(), "The out-of-process catalog server must start.");
        server.BeginOutputReadLine();
        server.BeginErrorReadLine();
        return server;
    }

    private static async Task WaitForHealthAsync(HttpClient client)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            try
            {
                using var response = await client.GetAsync("/health");
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // The server is still starting; keep polling.
            }

            await Task.Delay(200);
        }

        Assert.Fail("The out-of-process catalog server never became healthy.");
    }

    private static void StopServer(System.Diagnostics.Process server)
    {
        try
        {
            if (!server.HasExited)
            {
                server.Kill(true);
                server.WaitForExit(5000);
            }
        }
        catch (InvalidOperationException)
        {
            // The server already exited; nothing to stop.
        }
        finally
        {
            server.Dispose();
        }
    }

    private static async Task<int> CountRowsAsync(string dbPath)
    {
        using var connection = new SqliteConnection($"Data Source={dbPath}");
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM CatalogItems";
        var count = await command.ExecuteScalarAsync();
        return Convert.ToInt32(count);
    }

    // E9: cancellation. A request cancelled before sending never reaches
    // the store: the client observes cancellation and zero rows exist.
    [Fact]
    public async Task E9_CancelledRequest_WritesNoPartialRow()
    {
        var dbPath = CatalogWebFactory.NewDbPath();
        try
        {
            using var factory = new CatalogWebFactory(dbPath);
            var client = factory.CreateClient();
            var payload = JsonSerializer.Serialize(new { name = "Cypress", priceTicks = 30L });

            using var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => client.PostAsync("/items", E2EHelpers.JsonBody(payload), cancelled.Token));
            Assert.Equal(0, factory.CountRows());
        }
        finally
        {
            CatalogWebFactory.DeleteDb(dbPath);
            CatalogWebFactory.AssertDbDeleted(dbPath);
        }
    }
}
