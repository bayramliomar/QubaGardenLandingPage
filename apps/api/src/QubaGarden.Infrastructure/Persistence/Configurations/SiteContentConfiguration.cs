using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QubaGarden.Domain.Content;
using QubaGarden.Infrastructure.Content;

namespace QubaGarden.Infrastructure.Persistence.Configurations;

internal sealed class SiteContentConfiguration :
    IEntityTypeConfiguration<MediaAsset>,
    IEntityTypeConfiguration<SiteSection>,
    IEntityTypeConfiguration<SectionRevision>
{
    public void Configure(EntityTypeBuilder<MediaAsset> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("media_assets");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(m => m.Kind).HasColumnName("kind").IsRequired();
        builder.Property(m => m.Location).HasColumnName("location").HasMaxLength(500).IsRequired();
        builder.Property(m => m.SizeBytes).HasColumnName("size_bytes").IsRequired();
        builder.Property(m => m.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.HasData(DefaultSiteContent.Media);
    }

    public void Configure(EntityTypeBuilder<SiteSection> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("site_sections");
        builder.HasKey(s => s.Key);
        builder.Property(s => s.Key).HasColumnName("key").ValueGeneratedNever();
        builder.Property(s => s.MediaIds).HasColumnName("media_ids").IsRequired();
        builder.Property(s => s.Version).HasColumnName("version").IsConcurrencyToken().IsRequired();
        builder.Property(s => s.UpdatedAt).HasColumnName("updated_at").IsRequired();
        builder.HasData(DefaultSiteContent.Sections);
    }

    public void Configure(EntityTypeBuilder<SectionRevision> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("site_section_revisions");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(r => r.Section).HasColumnName("section_key").IsRequired();
        builder.Property(r => r.MediaIds).HasColumnName("media_ids").IsRequired();
        builder.Property(r => r.ReplacedBy).HasColumnName("replaced_by").HasMaxLength(200).IsRequired();
        builder.Property(r => r.ReplacedAt).HasColumnName("replaced_at").IsRequired();
        builder.HasIndex(r => new { r.Section, r.ReplacedAt }).HasDatabaseName("ix_site_section_revisions_section_at");
    }
}
