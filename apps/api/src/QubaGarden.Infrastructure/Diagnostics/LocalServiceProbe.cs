using Microsoft.Extensions.Configuration;
using QubaGarden.Application.Abstractions;

namespace QubaGarden.Infrastructure.Diagnostics;

/// <summary>Eyni serverdəki proqramlara qoşulur (<c>Bot:Services:{ad}</c> = ünvan). İstənilən cavab "işləyir" deməkdir.</summary>
internal sealed class LocalServiceProbe(HttpClient http, IConfiguration configuration) : IServiceProbe
{
    private const int Attempts = 3;

    public async Task<IReadOnlyDictionary<string, bool>> CheckAsync(CancellationToken cancellationToken)
    {
        var services = configuration.GetSection("Bot:Services").GetChildren().ToList();
        var states = await Task.WhenAll(services.Select(s => IsUpAsync(s.Value!, cancellationToken))).ConfigureAwait(false);

        return services.Zip(states).ToDictionary(pair => pair.First.Key, pair => pair.Second);
    }

    private async Task<bool> IsUpAsync(string address, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var url) || !url.IsLoopback)
        {
            throw new InvalidOperationException("Bot:Services yalnız bu serverin öz ünvanları ola bilər.");
        }

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
                return true;
            }
            catch (Exception error) when (error is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                if (attempt == Attempts)
                {
                    return false;
                }
            }

            // Yeni versiya qoyulanda proqram bir neçə saniyə sönür — bu, problem deyil.
            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken).ConfigureAwait(false);
        }
    }
}
