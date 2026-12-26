using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QubaGarden.Domain.Channels;

namespace QubaGarden.Infrastructure.Persistence.Configurations;

internal sealed class PlatformClosureConfiguration : IEntityTypeConfiguration<PlatformClosure>
{
    public void Configure(EntityTypeBuilder<PlatformClosure> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("platform_closures", table => table.HasCheckConstraint("ck_platform_closures_range_valid", "end_date > start_date"));
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(c => c.ListingId).HasColumnName("listing_id").IsRequired();
        builder.ComplexProperty(c => c.Range, range =>
        {
            range.Property(r => r.Start).HasColumnName("start_date").IsRequired();
            range.Property(r => r.End).HasColumnName("end_date").IsRequired();
        });

        builder.HasOne<ChannelListing>().WithMany().HasForeignKey(c => c.ListingId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(c => c.ListingId).HasDatabaseName("ix_platform_closures_listing");
    }
}
