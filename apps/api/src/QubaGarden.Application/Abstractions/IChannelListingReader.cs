using QubaGarden.Domain.Channels;

namespace QubaGarden.Application.Abstractions;

/// <summary>Platforma elanlarını oxuyur.</summary>
public interface IChannelListingReader
{
    /// <summary>
    /// İxrac tokeninə görə elanı tapır; token tanınmırsa <c>null</c>.
    /// </summary>
    /// <remarks>
    /// Token açıq mətn kimi saxlanmır — hash-ləmə və müqayisə <c>Infrastructure</c>
    /// qatının işidir. Müqayisə sabit vaxtlı olmalıdır (SECURITY.md).
    /// </remarks>
    Task<ChannelListing?> FindByExportTokenAsync(string token, CancellationToken cancellationToken);

    /// <summary>Aktiv elanlar — sinxronizasiya və təsir önizləməsi üçün.</summary>
    Task<IReadOnlyList<ChannelListing>> GetActiveAsync(CancellationToken cancellationToken);
}
