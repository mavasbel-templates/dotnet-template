using System.Text;
using System.Text.Json;
using Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace E2ETests;

// Real composition root (WebApplicationFactory) plus the real EF Core
// SQLite store. Every test owns one database file under $TMPDIR/step6,
// created fresh per test and deleted afterwards: never the repo, never
// a shared catalog.db.
public sealed class CatalogWebFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath;

    public CatalogWebFactory(string dbPath)
    {
        _dbPath = dbPath;
    }

    public string DbPath => _dbPath;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["Catalog:DbPath"] = _dbPath }));
    }

    // Independent inventory oracle: counts stored rows through a fresh
    // scope, never through the response under test.
    public int CountRows()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        return db.CatalogItems.Count();
    }

    public static string NewDbPath()
    {
        var tmp = Environment.GetEnvironmentVariable("TMPDIR");
        var dir = string.IsNullOrEmpty(tmp) ? Path.GetTempPath() : tmp;
        dir = Path.Combine(dir, "step6");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, $"catalog-{Guid.NewGuid():N}.db");
    }

    public static void DeleteDb(string path)
    {
        foreach (var suffix in new[] { string.Empty, "-shm", "-wal", "-journal" })
        {
            var file = path + suffix;
            if (File.Exists(file))
            {
                File.Delete(file);
            }
        }
    }

    public static void AssertDbDeleted(string path)
    {
        foreach (var suffix in new[] { string.Empty, "-shm", "-wal", "-journal" })
        {
            Assert.False(File.Exists(path + suffix), $"Owned file was not cleaned up: {path + suffix}");
        }
    }
}

// Shared HTTP and HTML helpers for the e2e tier.
internal static class E2EHelpers
{
    public static StringContent JsonBody(string raw) =>
        new(raw, Encoding.UTF8, "application/json");

    public static int CountOccurrences(string haystack, string needle)
    {
        var count = 0;
        var index = 0;
        while (true)
        {
            index = haystack.IndexOf(needle, index, StringComparison.Ordinal);
            if (index < 0)
            {
                return count;
            }

            count++;
            index += needle.Length;
        }
    }

    public static void AssertErrorShape(string body, string expectedCode)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        Assert.Equal(JsonValueKind.Object, root.ValueKind);
        Assert.True(root.TryGetProperty("code", out var code), "Error body must carry code.");
        Assert.True(root.TryGetProperty("message", out _), "Error body must carry message.");
        Assert.Equal(expectedCode, code.GetString());
    }
}
