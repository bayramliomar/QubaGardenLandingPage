using Microsoft.EntityFrameworkCore;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;

namespace QubaGarden.Infrastructure.Persistence;

/// <summary>Yeganə DbContext. Sxem <c>snake_case</c>-dir — Postgres konvensiyası.</summary>
public sealed class QubaGardenDbContext(DbContextOptions<QubaGardenDbContext> options)
    : DbContext(options)
{
    public DbSet<CalendarBlock> Blocks => Set<CalendarBlock>();

    public DbSet<ChannelListing> Listings => Set<ChannelListing>();

    public DbSet<AuditEntry> AuditLog => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(QubaGardenDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
}
