using KargonomiDesktop.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KargonomiDesktop.Storage;

public sealed class LocalDbContext(DbContextOptions<LocalDbContext> options) : DbContext(options)
{
    public DbSet<JournalRow> Journal => Set<JournalRow>();
    public DbSet<DraftRow> Drafts => Set<DraftRow>();
    public DbSet<LocationRow> Locations => Set<LocationRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<JournalRow>(row =>
        {
            row.ToTable("journal");
            row.HasKey(item => item.ClientKey);
            row.Property(item => item.ClientKey).HasMaxLength(36);
            row.Property(item => item.Fingerprint).HasMaxLength(64);
            row.Property(item => item.MatchKey).HasMaxLength(64);
            row.Property(item => item.State).HasConversion<string>().HasMaxLength(16);
            row.HasIndex(item => item.Fingerprint);
        });
        modelBuilder.Entity<DraftRow>(row =>
        {
            row.ToTable("draft", table => table.HasCheckConstraint("ck_draft_single", "Id = 1"));
            row.HasKey(item => item.Id);
            row.Property(item => item.Id).ValueGeneratedNever();
        });
        modelBuilder.Entity<LocationRow>(row =>
        {
            row.ToTable("location_cache");
            row.HasKey(item => item.Key);
            row.Property(item => item.Key).HasMaxLength(64);
        });
    }
}

public sealed class JournalRow
{
    public required string ClientKey { get; init; }
    public required byte[] ProtectedBuyerName { get; init; }
    public required string Fingerprint { get; init; }
    public required string MatchKey { get; init; }
    public required PendingState State { get; set; }
    public required long StartedAtMs { get; init; }
    public long? ShipmentId { get; set; }
}

public sealed class DraftRow
{
    public required int Id { get; init; }
    public required byte[] ProtectedContent { get; set; }
    public required long SavedAtMs { get; set; }
}

public sealed class LocationRow
{
    public required string Key { get; init; }
    public required string Json { get; set; }
    public required long StoredAtMs { get; set; }
}

internal sealed class DesignTimeFactory : IDesignTimeDbContextFactory<LocalDbContext>
{
    public LocalDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<LocalDbContext>().UseSqlite("Data Source=design.db").Options);
}
