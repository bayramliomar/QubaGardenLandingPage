using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QubaGarden.Domain.Channels;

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

        // SIRR — şifrələnmiş saxlanılır, API cavabına heç vaxt düşmür. SECURITY.md §1.
        builder.Property(l => l.ImportUrlEncrypted).HasColumnName("import_url_encrypted");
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
    }
}
