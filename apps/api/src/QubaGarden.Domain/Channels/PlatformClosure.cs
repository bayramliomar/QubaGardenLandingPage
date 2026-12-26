using QubaGarden.Domain.Common;

namespace QubaGarden.Domain.Channels;

/// <summary>
/// Platformanın bağlı göstərdiyi, amma öz rezervasiyası olmayan günlər: başqa təqvimdən götürüb və ya orada əl ilə bağlanıb.
/// </summary>
/// <remarks>
/// Kimin rezervasiyası olduğu bilinmir, ona görə blok deyil və <b>heç vaxt ixrac olunmur</b> (ADR-0008, ADR-0013).
/// Saytda, paneldə və söhbətdə isə gün dolu sayılır.
/// </remarks>
public sealed class PlatformClosure
{
    private PlatformClosure()
    {
    }

    public Guid Id { get; private set; }

    public Guid ListingId { get; private set; }

    public DateRange Range { get; private set; }

    public static PlatformClosure Create(Guid listingId, DateRange range) =>
        new() { Id = Guid.CreateVersion7(), ListingId = listingId, Range = range };
}
