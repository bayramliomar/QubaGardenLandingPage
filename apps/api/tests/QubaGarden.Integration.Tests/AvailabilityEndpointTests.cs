using System.Globalization;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;

namespace QubaGarden.Integration.Tests;

/// <summary>Saytın təqvimi paneldən bağlanan günləri buradan öyrənir.</summary>
public sealed class AvailabilityEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly DateOnly Start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);

    private sealed class Blocks : IBlockReader
    {
        public Task<IReadOnlyList<CalendarBlock>> GetBlocksAsync(
            IReadOnlyCollection<UnitId> units, DateRange window, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CalendarBlock>>(
            [
                CalendarBlock.CreateManual(
                    UnitId.Floor1, new DateRange(Start, Start.AddDays(2)), "admin", DateTimeOffset.UtcNow.AddMinutes(-2), "gizli qeyd"),
                CalendarBlock.CreateManual(
                    UnitId.Floor2, new DateRange(Start, Start.AddDays(2)), "admin", DateTimeOffset.UtcNow, "hələ gözləyir"),
            ]);
    }

    private sealed class NoClosures : IPlatformClosureReader
    {
        public Task<IReadOnlyList<ClosedByPlatform>> GetAsync(DateRange window, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ClosedByPlatform>>([]);
    }

    [Fact]
    public async Task Elle_baglanan_gun_verilir_qeyd_ve_diger_mertebe_verilmir()
    {
        await using var host = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services
                .AddScoped<IBlockReader, Blocks>()
                .AddScoped<IPlatformClosureReader, NoClosures>()));
        using var client = host.CreateClient();

        using var response = await client.GetAsync(new Uri("/v1/availability", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();

        var closed = string.Create(
            CultureInfo.InvariantCulture, $$"""[{"start":"{{Start:yyyy-MM-dd}}","end":"{{Start.AddDays(2):yyyy-MM-dd}}"}]""");
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain($"\"floor1\":{closed}");
        body.ShouldContain($"\"wholeHouse\":{closed}");
        body.ShouldContain("\"floor2\":[]");
        body.ShouldNotContain("gizli");
    }
}
