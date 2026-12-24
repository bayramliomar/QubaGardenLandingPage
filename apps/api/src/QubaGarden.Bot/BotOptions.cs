using QubaGarden.Application.Admin;

namespace QubaGarden.Bot;

/// <param name="OwnerId">Botun danışdığı yeganə Telegram hesabı.</param>
/// <param name="PanelLink">Panelin gizli linki — <b>sirrdir</b>.</param>
/// <param name="StatePath">Nəyin bildirildiyini saxlayan fayl.</param>
/// <param name="LinkLifetime">Link mesajı nə qədər sonra silinir.</param>
public sealed record BotOptions(long OwnerId, Uri PanelLink, string StatePath, TimeSpan LinkLifetime)
{
    public static BotOptions Read(IConfiguration configuration)
    {
        var ownerId = configuration.GetValue<long>("Telegram:OwnerId");
        var key = configuration[EntryLink.Setting];

        if (ownerId <= 0 || string.IsNullOrEmpty(key)
            || !Uri.TryCreate(configuration[EntryLink.BaseUrlSetting], UriKind.Absolute, out var baseUrl)
            || configuration["Bot:StatePath"] is not { Length: > 0 } statePath)
        {
            throw new InvalidOperationException(
                $"Telegram:OwnerId, {EntryLink.Setting}, {EntryLink.BaseUrlSetting} və Bot:StatePath təyin edilməlidir.");
        }

        return new BotOptions(ownerId, EntryLink.To(baseUrl, key), statePath, TimeSpan.FromSeconds(60));
    }
}
