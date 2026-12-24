using QubaGarden.Application.Admin;

namespace QubaGarden.Admin;

/// <summary>Yalnız serverdə işləyən əmrlər. Hesab yaratmağın və şifrəni sıfırlamağın başqa yolu yoxdur.</summary>
internal static class AdminCommands
{
    private const string SetupLink = "setup-link";
    private const string ShowEntryLink = "entry-link";
    private const string Lock = "lock";

    public static bool IsKnown(string command) => command is SetupLink or ShowEntryLink or Lock;

    public static async Task<int> RunAsync(string command, IServiceProvider services, IConfiguration configuration)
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
}
