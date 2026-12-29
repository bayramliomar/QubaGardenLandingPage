using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QubaGarden.Domain.Bookings;

namespace QubaGarden.Infrastructure.Persistence.Configurations;

internal sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>, IEntityTypeConfiguration<DiscountRequest>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("bookings");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(b => b.Number).HasColumnName("number").UseIdentityAlwaysColumn().HasIdentityOptions(startValue: 1001);
        builder.Property(b => b.Unit).HasColumnName("unit_id").IsRequired();
        builder.ComplexProperty(b => b.Range, range =>
        {
            range.Property(r => r.Start).HasColumnName("start_date").IsRequired();
            range.Property(r => r.End).HasColumnName("end_date").IsRequired();
        });
        builder.Property(b => b.Guests).HasColumnName("guests").IsRequired();
        builder.Property(b => b.Name).HasColumnName("name").HasMaxLength(Booking.MaxNameLength).IsRequired();
        builder.Property(b => b.Phone).HasColumnName("phone").HasMaxLength(16).IsRequired();
        builder.Property(b => b.Total).HasColumnName("total").IsRequired();
        builder.Property(b => b.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(b => b.ExpiresAt).HasColumnName("expires_at").IsRequired();
        builder.Property(b => b.SaidPaidAt).HasColumnName("said_paid_at");
        builder.Property(b => b.ConfirmedAt).HasColumnName("confirmed_at");
        builder.HasIndex(b => b.Number).IsUnique().HasDatabaseName("ux_bookings_number");
        builder.HasIndex(b => b.ExpiresAt).HasDatabaseName("ix_bookings_expires_at");
        builder.ToTable(t => t.HasCheckConstraint("ck_bookings_range_valid", "end_date > start_date"));
    }

    public void Configure(EntityTypeBuilder<DiscountRequest> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("discount_requests");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(r => r.Number).HasColumnName("number").UseIdentityAlwaysColumn();
        builder.Property(r => r.ConversationId).HasColumnName("conversation_id").IsRequired();
        builder.Property(r => r.Unit).HasColumnName("unit_id").IsRequired();
        builder.ComplexProperty(r => r.Range, range =>
        {
            range.Property(r => r.Start).HasColumnName("start_date").IsRequired();
            range.Property(r => r.End).HasColumnName("end_date").IsRequired();
        });
        builder.Property(r => r.Total).HasColumnName("total").IsRequired();
        builder.Property(r => r.WantedTotal).HasColumnName("wanted_total").IsRequired();
        builder.Property(r => r.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(r => r.IsAccepted).HasColumnName("is_accepted");
        builder.HasIndex(r => r.Number).IsUnique().HasDatabaseName("ux_discount_requests_number");
        builder.HasIndex(r => r.ConversationId).HasDatabaseName("ix_discount_requests_conversation");
        builder.HasIndex(r => r.CreatedAt).HasDatabaseName("ix_discount_requests_created_at");
    }
}
