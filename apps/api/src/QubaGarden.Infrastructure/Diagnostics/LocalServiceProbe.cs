using System.Net.Http.Json;
using System.Text.Json;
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

    /// <summary><c>Bot:Features:{ad}</c> = <c>{"enabled": …}</c> qaytaran ünvan.</summary>
    public async Task<IReadOnlyDictionary<string, bool?>> GetFeaturesAsync(CancellationToken cancellationToken)
    {
        var features = configuration.GetSection("Bot:Features").GetChildren().ToList();
        var states = await Task.WhenAll(features.Select(f => IsEnabledAsync(f.Value!, cancellationToken))).ConfigureAwait(false);

        return features.Zip(states).ToDictionary(pair => pair.First.Key, pair => pair.Second);
    }

    private sealed record Feature(bool Enabled);

    private async Task<bool?> IsEnabledAsync(string address, CancellationToken cancellationToken)
    {
        try
        {
            return (await http.GetFromJsonAsync<Feature>(LocalUrl(address), cancellationToken).ConfigureAwait(false))?.Enabled;
        }
        catch (Exception error) when (error is HttpRequestException or JsonException
            || (error is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return null;
        }
    }

    private static Uri LocalUrl(string address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var url) && url.IsLoopback
            ? url
            : throw new InvalidOperationException("Bot:Services və Bot:Features yalnız bu serverin öz ünvanları ola bilər.");

    private async Task<bool> IsUpAsync(string address, CancellationToken cancellationToken)
    {
        var url = LocalUrl(address);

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
