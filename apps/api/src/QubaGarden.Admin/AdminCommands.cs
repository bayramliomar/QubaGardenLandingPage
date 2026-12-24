using System.Net;
using QubaGarden.Application.Admin;

namespace QubaGarden.Admin;

/// <summary>Yalnız serverdə işləyən əmrlər. Hesab yaratmağın və şifrəni sıfırlamağın başqa yolu yoxdur.</summary>
internal static class AdminCommands
{
    private const string SetupLink = "setup-link";
    private const string ShowEntryLink = "entry-link";
    private const string Lock = "lock";
    private const string Unblock = "unblock";

    public static bool IsKnown(string command) => command is SetupLink or ShowEntryLink or Lock or Unblock;

    public static async Task<int> RunAsync(string command, string? argument, IServiceProvider services, IConfiguration configuration)
    {
        if (!Uri.TryCreate(configuration[EntryLink.BaseUrlSetting], UriKind.Absolute, out var baseUrl))
        {
            await Console.Error.WriteLineAsync("Admin:PublicBaseUrl təyin edilməyib.").ConfigureAwait(false);
            return 2;
        }

        var key = configuration[EntryLink.Setting];

        if (command == ShowEntryLink)
        {
            await Console.Out.WriteLineAsync(EntryLink.To(baseUrl, key).ToString()).ConfigureAwait(false);
            return 0;
        }

        var scope = services.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            if (command == Unblock)
            {
                return await UnblockAsync(argument, scope.ServiceProvider.GetRequiredService<AddressGuard>()).ConfigureAwait(false);
            }

            var setup = scope.ServiceProvider.GetRequiredService<AdminSetup>();

            if (command == Lock)
            {
                await setup.LockAsync().ConfigureAwait(false);
                await Console.Out.WriteLineAsync("Bütün girişlər bağlandı.").ConfigureAwait(false);
                return 0;
            }

            // Token # işarəsindən sonradır: brauzer onu serverə göndərmir, log-a düşmür.
            var token = await setup.CreateLinkTokenAsync().ConfigureAwait(false);
            await Console.Out.WriteLineAsync($"{EntryLink.To(baseUrl, key, "setup")}#{token}").ConfigureAwait(false);
            return 0;
        }
    }

    // Windows terminalında pozulmasın deyə yalnız ASCII hərflər.
    private static async Task<int> UnblockAsync(string? argument, AddressGuard guard)
    {
        if (!IPAddress.TryParse(argument, out var address))
        {
            await Console.Error.WriteLineAsync("IP unvani yazin, meselen: unblock 203.0.113.5").ConfigureAwait(false);
            return 2;
        }

        var unblocked = await guard.UnblockAsync(address, "server").ConfigureAwait(false);
        await Console.Out.WriteLineAsync(unblocked ? $"{address} acildi." : $"{address} bloklanmayib.").ConfigureAwait(false);
        return unblocked ? 0 : 1;
    }
}
