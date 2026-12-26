using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QubaGarden.Domain.Visits;

namespace QubaGarden.Infrastructure.Persistence.Configurations;

internal sealed class SiteVisitConfiguration : IEntityTypeConfiguration<SiteVisit>
{
    public void Configure(EntityTypeBuilder<SiteVisit> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("site_visits");

        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(v => v.StartedAt).HasColumnName("started_at").IsRequired();
        builder.Property(v => v.Day).HasColumnName("day").IsRequired();
        builder.Property(v => v.Country).HasColumnName("country").HasMaxLength(2);
        builder.Property(v => v.Address).HasColumnName("address").HasMaxLength(45);
        builder.Property(v => v.IsNewPerson).HasColumnName("is_new_person").IsRequired();
        builder.Property(v => v.IsOwner).HasColumnName("is_owner").IsRequired().HasDefaultValue(false);
        builder.Property(v => v.Seconds).HasColumnName("seconds").IsRequired();
        builder.Property(v => v.Actions).HasColumnName("actions").IsRequired();
        builder.Property(v => v.Steps).HasColumnName("steps").IsRequired().HasDefaultValueSql("'{}'");

        builder.HasIndex(v => v.Day).HasDatabaseName("ix_site_visits_day");
    }
}
