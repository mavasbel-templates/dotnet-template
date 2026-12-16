using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LiveTests;

// Run-owned SQLite files for the live tier. Databases live ONLY under
// $TMPDIR/step5 (one unique file per test); never the repo, never
// catalog.db. Callers dispose contexts first, then Delete the owned files.
internal static class LiveTestDb
{
    public static string TestDbDir
    {
        get
        {
            var tmp = Environment.GetEnvironmentVariable("TMPDIR");
            var dir = string.IsNullOrEmpty(tmp) ? Path.GetTempPath() : tmp;
            var step = Path.Combine(dir, "step5");
            Directory.CreateDirectory(step);
            return step;
        }
    }

    public static string NewPath() => Path.Combine(TestDbDir, $"catalog-{Guid.NewGuid():N}.db");

    public static string ConnectionString(string path) => $"Data Source={path}";

    public static CatalogDbContext Open(string path)
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseSqlite(ConnectionString(path))
            .Options;
        var db = new CatalogDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public static void Delete(string path)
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

    public static void AssertDeleted(string path)
    {
        foreach (var suffix in new[] { string.Empty, "-shm", "-wal", "-journal" })
        {
            Assert.False(File.Exists(path + suffix), $"Owned file was not cleaned up: {path + suffix}");
        }
    }
}
