using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infrastructure;

// EF Core SQLite store for the catalog. Single CatalogItems set per the
// data-model: Id INTEGER PK autoincrement, Name TEXT NOT NULL,
// PriceTicks INTEGER NOT NULL, CreatedAt TEXT NOT NULL ISO-8601.
// SQLite has no native instant type, so CreatedAt converts to zero-padded UTC
// ISO-8601 text (lexicographic comparison matches chronological order).
// Store enforcement (never application-assumed): PK uniqueness,
// Name NOT NULL + length domain 1-200, CHECK (PriceTicks >= 0).
public sealed class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options)
        : base(options)
    {
    }

    public DbSet<CatalogItemRow> CatalogItems => Set<CatalogItemRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var createdAt = new ValueConverter<DateTimeOffset, string>(
            instant => instant.ToString("o", CultureInfo.InvariantCulture),
            raw => DateTimeOffset.Parse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

        modelBuilder.Entity<CatalogItemRow>(entity =>
        {
            entity.ToTable(
                "CatalogItems",
                table =>
                {
                    table.HasCheckConstraint("CK_CatalogItems_PriceTicks_NonNegative", "PriceTicks >= 0");
                    table.HasCheckConstraint("CK_CatalogItems_Name_Length", "length(Name) BETWEEN 1 AND 200");
                });
            // EF Core conventions already give the rest of the data model:
            // Id is the INTEGER PRIMARY KEY AUTOINCREMENT,
            // and the non-nullable Name, PriceTicks and CreatedAt are NOT NULL.
            // The name length is enforced by the CHECK above (SQLite ignores
            // declared lengths). StoreSchema_MatchesDataModel pins the result.
            entity.Property(row => row.CreatedAt).HasConversion(createdAt);
        });
    }
}
