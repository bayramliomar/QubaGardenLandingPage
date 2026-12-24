using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QubaGarden.Domain.Calendar;

namespace QubaGarden.Infrastructure.Persistence.Configurations;

internal sealed class CalendarBlockConfiguration : IEntityTypeConfiguration<CalendarBlock>
{
    public void Configure(EntityTypeBuilder<CalendarBlock> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("calendar_blocks");

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(b => b.Unit).HasColumnName("unit_id").IsRequired();
        builder.Property(b => b.Source).HasColumnName("source").IsRequired();
        builder.Property(b => b.SourceChannel).HasColumnName("source_channel");

        // DateRange — value object, iki sütuna açılır.
        // Postgres daterange əvəzinə iki sütun: bax ADR-0007.
        builder.ComplexProperty(b => b.Range, range =>
        {
            range.Property(r => r.Start).HasColumnName("start_date").IsRequired();
            range.Property(r => r.End).HasColumnName("end_date").IsRequired();
        });

        builder.Property(b => b.ExternalUid).HasColumnName("external_uid").HasMaxLength(512);
        builder.Property(b => b.Note).HasColumnName("note").HasMaxLength(1000);
        builder.Property(b => b.CreatedBy).HasColumnName("created_by").HasMaxLength(200).IsRequired();
        builder.Property(b => b.CreatedAt).HasColumnName("created_at").IsRequired();

        // Doluluq sorğusu: WHERE unit_id = X AND start_date < :to AND end_date > :from
        builder.HasIndex(b => b.Unit)
            .HasDatabaseName("ix_calendar_blocks_unit_range")
            .IncludeProperties(b => new { b.Source, b.SourceChannel });

        // Təkrar idxalın qarşısını alır. Bölmə də açardadır: Airbnb eyni UID-i həm mərtəbənin,
        // həm bütün evin feed-ində göstərir.
        builder.HasIndex(b => new { b.SourceChannel, b.Unit, b.ExternalUid })
            .IsUnique()
            .HasDatabaseName("ux_calendar_blocks_channel_unit_uid")
            .HasFilter("external_uid IS NOT NULL");

        // Domain invariantı DB səviyyəsində:
        // idxal edilmiş blok mütləq kanal və UID daşıyır, manual blok heç birini daşımır.
        builder.ToTable(t => t.HasCheckConstraint(
            "ck_calendar_blocks_source_consistency",
            """
            (source = 1 AND source_channel IS NULL AND external_uid IS NULL)
            OR
            (source = 2 AND source_channel IS NOT NULL AND external_uid IS NOT NULL)
            """));

        // Yarıaçıq aralıq: son həmişə başlanğıcdan sonra.
        builder.ToTable(t => t.HasCheckConstraint(
            "ck_calendar_blocks_range_valid",
            "end_date > start_date"));
    }
}
