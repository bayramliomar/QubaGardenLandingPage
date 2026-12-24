using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;

namespace QubaGarden.Infrastructure.Persistence.Configurations;

internal sealed class ChannelListingConfiguration : IEntityTypeConfiguration<ChannelListing>
{
    public void Configure(EntityTypeBuilder<ChannelListing> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("channel_listings");

        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(l => l.Channel).HasColumnName("channel").IsRequired();
        builder.Property(l => l.Unit).HasColumnName("unit_id").IsRequired();
        builder.Property(l => l.ExternalId).HasColumnName("external_id").HasMaxLength(200).IsRequired();

        builder.Property(l => l.ExportTokenHash).HasColumnName("export_token_hash").HasMaxLength(200);

        builder.Property(l => l.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(l => l.LastSyncedAt).HasColumnName("last_synced_at");
        builder.Property(l => l.LastError).HasColumnName("last_error").HasMaxLength(2000);
        builder.Property(l => l.ConsecutiveFailures).HasColumnName("consecutive_failures").IsRequired();
        builder.Property(l => l.CreatedAt).HasColumnName("created_at").IsRequired();

        // Bir platformada bir bölmə üçün bir elan.
        builder.HasIndex(l => new { l.Channel, l.Unit })
            .IsUnique()
            .HasDatabaseName("ux_channel_listings_channel_unit");

        builder.HasIndex(l => l.ExportTokenHash)
            .IsUnique()
            .HasDatabaseName("ux_channel_listings_export_token")
            .HasFilter("export_token_hash IS NOT NULL");

        Seed(builder);
    }

    /// <summary>
    /// Mövcud elanlar (ARCHITECTURE.md §6). ID və tarixlər sabitdir — əks halda hər
    /// migration bu sətirləri dəyişmiş sayardı.
    /// </summary>
    private static void Seed(EntityTypeBuilder<ChannelListing> builder)
    {
        var createdAt = new DateTimeOffset(2026, 12, 24, 0, 0, 0, TimeSpan.Zero);

        builder.HasData(
            Listing(1, Channel.Airbnb, UnitId.Floor1, "1721700918778425393"),
            Listing(2, Channel.Airbnb, UnitId.Floor2, "1720411060516391898"),
            Listing(3, Channel.Airbnb, UnitId.WholeHouse, "1726596390666088734"),
            // Booking-in elan nömrələri hələ məlum deyil — yer tutucudur.
            Listing(4, Channel.Booking, UnitId.Floor1, "booking-floor1"),
            Listing(5, Channel.Booking, UnitId.Floor2, "booking-floor2"),
            Listing(6, Channel.Vrbo, UnitId.Floor1, "5612363"));

        object Listing(int number, Channel channel, UnitId unit, string externalId) => new
        {
            Id = new Guid($"019b0000-0000-7000-8000-{number:D12}"),
            Channel = channel,
            Unit = unit,
            ExternalId = externalId,
            IsActive = true,
            ConsecutiveFailures = 0,
            CreatedAt = createdAt,
        };
    }
}
