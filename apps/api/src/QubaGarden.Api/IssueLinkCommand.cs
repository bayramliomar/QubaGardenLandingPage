using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Channels;

namespace QubaGarden.Api;

/// <summary>
/// <c>QubaGarden.Api issue-link booking floor1</c> — platforma üçün təqvim linki yaradır.
/// </summary>
/// <remarks>Linki yalnız bir dəfə stdout-a yazır; bazada açıq mətni qalmır.</remarks>
internal static class IssueLinkCommand
{
    public const string Name = "issue-link";

    public static async Task<int> RunAsync(IServiceProvider services, IConfiguration configuration, string[] args)
    {
        if (args is not [_, var channelName, var unitName]
            || !Enum.TryParse<Channel>(channelName, ignoreCase: true, out var channel)
            || !Enum.IsDefined(channel)
            || !CalendarFeedEndpoint.TryParseUnit(unitName, out var unit))
        {
            await Console.Error.WriteLineAsync($"İstifadə: {Name} <airbnb|booking|vrbo> <floor1|floor2|whole>").ConfigureAwait(false);
            return 2;
        }

        // Token yaranmazdan əvvəl yoxlanılır — yoxsa link itər, token isə bazada qalardı.
        if (!Uri.TryCreate(configuration["Export:PublicBaseUrl"], UriKind.Absolute, out var baseUrl))
        {
            await Console.Error.WriteLineAsync("Export:PublicBaseUrl təyin edilməyib.").ConfigureAwait(false);
            return 2;
        }

        var scope = services.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var token = await scope.ServiceProvider.GetRequiredService<IExportTokenWriter>()
                .IssueAsync(channel, unit, CancellationToken.None)
                .ConfigureAwait(false);

            await Console.Out
                .WriteLineAsync($"{new Uri(baseUrl, CalendarFeedEndpoint.Path(unit))}?token={token}")
                .ConfigureAwait(false);
        }

        return 0;
    }
}
