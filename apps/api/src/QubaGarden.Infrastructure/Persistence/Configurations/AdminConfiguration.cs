using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QubaGarden.Domain.Admin;

namespace QubaGarden.Infrastructure.Persistence.Configurations;

internal sealed class AdminConfiguration : IEntityTypeConfiguration<AdminAccount>, IEntityTypeConfiguration<AdminSession>
{
    public void Configure(EntityTypeBuilder<AdminAccount> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("admin_accounts");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(a => a.PasswordHash).HasColumnName("password_hash").HasMaxLength(200);
        builder.Property(a => a.ProtectedTotpSecret).HasColumnName("protected_totp_secret").HasMaxLength(500);
        builder.Property(a => a.LastTotpStep).HasColumnName("last_totp_step").IsRequired();
        builder.Property(a => a.RecoveryCodeHashes).HasColumnName("recovery_code_hashes").IsRequired();
        builder.Property(a => a.FailedAttempts).HasColumnName("failed_attempts").IsRequired();
        builder.Property(a => a.LockedUntil).HasColumnName("locked_until");
        builder.Property(a => a.SetupTokenHash).HasColumnName("setup_token_hash").HasMaxLength(64);
        builder.Property(a => a.SetupExpiresAt).HasColumnName("setup_expires_at");
        builder.Property(a => a.PendingTotpSecret).HasColumnName("pending_totp_secret").HasMaxLength(500);

        // Postgres-in sətir versiyası: paralel giriş cəhdləri sayğacı ötürə bilmir.
        builder.Property<uint>("xmin").IsRowVersion();
    }

    public void Configure(EntityTypeBuilder<AdminSession> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("admin_sessions");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(s => s.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
        builder.Property(s => s.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(s => s.LastSeenAt).HasColumnName("last_seen_at").IsRequired();
        builder.HasIndex(s => s.TokenHash).IsUnique().HasDatabaseName("ux_admin_sessions_token_hash");
    }
}
