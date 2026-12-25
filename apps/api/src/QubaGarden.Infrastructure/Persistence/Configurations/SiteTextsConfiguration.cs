using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QubaGarden.Domain.Content;
using QubaGarden.Infrastructure.Content;

namespace QubaGarden.Infrastructure.Persistence.Configurations;

internal sealed class SiteTextsConfiguration : IEntityTypeConfiguration<SiteTexts>, IEntityTypeConfiguration<TextRevision>
{
    public void Configure(EntityTypeBuilder<SiteTexts> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("site_texts");
        builder.HasKey(t => t.Group);
        builder.Property(t => t.Group).HasColumnName("text_group").ValueGeneratedNever();
        AsJson(builder.Property(t => t.Values));
        builder.Property(t => t.Version).HasColumnName("version").IsConcurrencyToken().IsRequired();
        builder.Property(t => t.UpdatedAt).HasColumnName("updated_at").IsRequired();
        builder.HasData(DefaultSiteContent.Texts);
    }

    public void Configure(EntityTypeBuilder<TextRevision> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("site_text_revisions");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(r => r.Group).HasColumnName("text_group").IsRequired();
        AsJson(builder.Property(r => r.Values));
        builder.Property(r => r.ReplacedBy).HasColumnName("replaced_by").HasMaxLength(200).IsRequired();
        builder.Property(r => r.ReplacedAt).HasColumnName("replaced_at").IsRequired();
        builder.HasIndex(r => new { r.Group, r.ReplacedAt }).HasDatabaseName("ix_site_text_revisions_group_at");
    }

    // Siyahı yerində dəyişmir, həmişə bütöv əvəz olunur — istinadın müqayisəsi kifayətdir.
    private static void AsJson(PropertyBuilder<Dictionary<string, string>> property) => property
        .HasColumnName("texts")
        .HasColumnType("jsonb")
        .HasConversion(
            values => JsonSerializer.Serialize(values, JsonSerializerOptions.Default),
            json => JsonSerializer.Deserialize<Dictionary<string, string>>(json, JsonSerializerOptions.Default)!,
            new ValueComparer<Dictionary<string, string>>(
                (left, right) => ReferenceEquals(left, right), values => values.Count, values => values))
        .IsRequired();
}
