using QubaGarden.Application.Alerts;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;

namespace QubaGarden.Bot;

/// <summary>Platformaların yeniləmə səhifələri. Sirr deyil: açmaq üçün platformaya giriş lazımdır.</summary>
public static class RefreshPages
{
    public const string Section = "RefreshPages";

    private sealed record Setting(Channel Channel, UnitId[] Units, Uri Address);

    public static IReadOnlyList<RefreshPage> Read(IConfiguration configuration)
    {
        var settings = configuration.GetSection(Section).Get<Setting[]>() ?? [];

        return settings.Length > 0 && settings.All(page => page.Units.Length > 0 && page.Address.Scheme == Uri.UriSchemeHttps)
            ? [.. settings.Select(page => new RefreshPage(page.Channel, page.Units, page.Address))]
            : throw new InvalidOperationException($"{Section} təyin edilməyib və ya səhvdir.");
    }
}
