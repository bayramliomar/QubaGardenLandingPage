using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Domain.Calendar;

/// <summary>
/// Bir bölmənin bir tarix aralığında dolu olması.
/// </summary>
/// <remarks>
/// <para>
/// Bloklar <b>üst-üstə düşə bilər</b> və bu normaldır: eyni günü həm Airbnb rezervasiyası,
/// həm də Booking bloku örtə bilər. Ona görə DB-də üst-üstə düşməyə qadağa qoyulmur.
/// </para>
/// <para>
/// İdxal edilmiş blokun <see cref="ExternalUid"/>-i olmalıdır — təkrar idxalda eyni blokun
/// ikinci dəfə yaradılmasının qarşısını alır.
/// </para>
/// </remarks>
public sealed class CalendarBlock
{
    private CalendarBlock(
        Guid id,
        UnitId unit,
        DateRange range,
        BlockSource source,
        Channel? sourceChannel,
        string? externalUid,
        string? note,
        string createdBy,
        DateTimeOffset createdAt)
    {
        Id = id;
        Unit = unit;
        Range = range;
        Source = source;
        SourceChannel = sourceChannel;
        ExternalUid = externalUid;
        Note = note;
        CreatedBy = createdBy;
        CreatedAt = createdAt;
    }

    /// <summary>EF Core üçün.</summary>
    private CalendarBlock()
    {
        CreatedBy = string.Empty;
    }

    public Guid Id { get; private set; }

    public UnitId Unit { get; private set; }

    public DateRange Range { get; private set; }

    public BlockSource Source { get; private set; }

    /// <summary>
    /// İdxal edilmiş bloklar üçün mənbə platforma. <see cref="BlockSource.Manual"/> üçün <c>null</c>.
    /// </summary>
    public Channel? SourceChannel { get; private set; }

    /// <summary>iCal <c>VEVENT UID</c>. İdxal edilmiş bloklar üçün məcburidir.</summary>
    public string? ExternalUid { get; private set; }

    public string? Note { get; private set; }

    /// <summary>Admin istifadəçi adı, yaxud idxal üçün kanal adı.</summary>
    public string CreatedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Admin paneldən və ya birbaşa sifarişdən yaradılan blok.</summary>
    public static CalendarBlock CreateManual(
        UnitId unit,
        DateRange range,
        string createdBy,
        DateTimeOffset createdAt,
        string? note = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(createdBy);

        return new CalendarBlock(
            Guid.CreateVersion7(createdAt),
            ValidateUnit(unit),
            range,
            BlockSource.Manual,
            sourceChannel: null,
            externalUid: null,
            note,
            createdBy,
            createdAt);
    }

    /// <summary>OTA feed-indən idxal edilən blok.</summary>
    public static CalendarBlock CreateImported(
        UnitId unit,
        DateRange range,
        Channel sourceChannel,
        string externalUid,
        DateTimeOffset createdAt,
        string? note = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(externalUid);

        if (!Enum.IsDefined(sourceChannel))
        {
            throw new DomainException($"Naməlum kanal: {(int)sourceChannel}");
        }

        if (sourceChannel == Channel.Direct)
        {
            throw new DomainException(
                $"{nameof(Channel.Direct)} feed-i yoxdur — birbaşa sifarişlər manual blok olmalıdır.");
        }

        return new CalendarBlock(
            Guid.CreateVersion7(createdAt),
            ValidateUnit(unit),
            range,
            BlockSource.Imported,
            sourceChannel,
            externalUid,
            note,
            createdBy: sourceChannel.ToString(),
            createdAt);
    }

    /// <summary>
    /// Bu blok verilən platformanın öz məlumatıdırmı.
    /// Export feed-i belə blokları həmin platformaya geri göndərmir — "kabus blok" dövrəsini qırır.
    /// Bax: ADR-0004.
    /// </summary>
    public bool OriginatesFrom(Channel channel) =>
        Source == BlockSource.Imported && SourceChannel == channel;

    /// <summary>Saytda və platformalarda görünür. Paneldən bağlanan gün <see cref="ChangeHold.Delay"/> gözləyir.</summary>
    public bool IsPublished(DateTimeOffset now) => Source != BlockSource.Manual || now - CreatedAt >= ChangeHold.Delay;

    /// <summary>Sinxronizasiya bu bloku silə bilərmi. Manual bloklara heç vaxt toxunulmur.</summary>
    public bool IsOwnedBySync => Source == BlockSource.Imported;

    private static UnitId ValidateUnit(UnitId unit) =>
        Enum.IsDefined(unit) ? unit : throw new DomainException($"Naməlum bölmə: {(int)unit}");
}
