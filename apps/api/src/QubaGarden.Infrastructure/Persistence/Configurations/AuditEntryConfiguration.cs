using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QubaGarden.Domain.Audit;

namespace QubaGarden.Infrastructure.Persistence.Configurations;

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // Append-only. UPDATE/DELETE icazəsi tətbiq DB rolundan alınır — bax SECURITY.md §7.
        builder.ToTable("audit_log");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(a => a.Action).HasColumnName("action").HasMaxLength(100).IsRequired();
        builder.Property(a => a.Unit).HasColumnName("unit_id");
        builder.Property(a => a.Actor).HasColumnName("actor").HasMaxLength(200).IsRequired();
        builder.Property(a => a.Details).HasColumnName("details").HasMaxLength(4000).IsRequired();
        builder.Property(a => a.OccurredAt).HasColumnName("occurred_at").IsRequired();

        builder.HasIndex(a => a.OccurredAt).HasDatabaseName("ix_audit_log_occurred_at");
        builder.HasIndex(a => a.Action).HasDatabaseName("ix_audit_log_action");
    }
}
