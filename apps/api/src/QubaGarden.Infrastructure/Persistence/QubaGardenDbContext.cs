using Microsoft.EntityFrameworkCore;
using QubaGarden.Domain.Admin;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Chat;
using QubaGarden.Domain.Content;
using QubaGarden.Domain.Visits;

namespace QubaGarden.Infrastructure.Persistence;

/// <summary>Yeganə DbContext. Sxem <c>snake_case</c>-dir — Postgres konvensiyası.</summary>
public sealed class QubaGardenDbContext(DbContextOptions<QubaGardenDbContext> options)
    : DbContext(options)
{
    public DbSet<CalendarBlock> Blocks => Set<CalendarBlock>();

    public DbSet<ChannelListing> Listings => Set<ChannelListing>();

    public DbSet<PlatformClosure> PlatformClosures => Set<PlatformClosure>();

    public DbSet<AuditEntry> AuditLog => Set<AuditEntry>();

    public DbSet<MediaAsset> Media => Set<MediaAsset>();

    public DbSet<SiteSection> SiteSections => Set<SiteSection>();

    public DbSet<SectionRevision> SectionRevisions => Set<SectionRevision>();

    public DbSet<SiteTexts> SiteTexts => Set<SiteTexts>();

    public DbSet<TextRevision> TextRevisions => Set<TextRevision>();

    public DbSet<AdminAccount> AdminAccounts => Set<AdminAccount>();

    public DbSet<AdminSession> AdminSessions => Set<AdminSession>();

    public DbSet<SiteVisit> Visits => Set<SiteVisit>();

    public DbSet<OwnerAddress> OwnerAddresses => Set<OwnerAddress>();

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<AssistantNotes> AssistantNotes => Set<AssistantNotes>();

    public DbSet<Booking> Bookings => Set<Booking>();

    public DbSet<DiscountRequest> DiscountRequests => Set<DiscountRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(QubaGardenDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
}
