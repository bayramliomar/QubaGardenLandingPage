using QubaGarden.Admin.Security;
using QubaGarden.Application.Admin;

namespace QubaGarden.Admin;

/// <summary>Yalnız serverdə işləyən əmrlər. Hesab yaratmağın və şifrəni sıfırlamağın başqa yolu yoxdur.</summary>
internal static class AdminCommands
{
    private const string SetupLink = "setup-link";
    private const string EntryLink = "entry-link";
    private const string Lock = "lock";

    public static bool IsKnown(string command) => command is SetupLink or EntryLink or Lock;

    public static async Task<int> RunAsync(string command, IServiceProvider services, IConfiguration configuration)
    {
        if (!Uri.TryCreate(configuration["Admin:PublicBaseUrl"], UriKind.Absolute, out var baseUrl))
        {
            await Console.Error.WriteLineAsync("Admin:PublicBaseUrl təyin edilməyib.").ConfigureAwait(false);
            return 2;
        }

        var key = configuration[EntryKey.Setting];

        if (command == EntryLink)
        {
            await Console.Out.WriteLineAsync(new Uri(baseUrl, EntryKey.PathTo(key, string.Empty)).ToString()).ConfigureAwait(false);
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
            await Console.Out.WriteLineAsync($"{new Uri(baseUrl, EntryKey.PathTo(key, "setup"))}#{token}").ConfigureAwait(false);
            return 0;
        }
    }
}
