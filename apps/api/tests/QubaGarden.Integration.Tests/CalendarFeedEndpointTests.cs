using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using QubaGarden.Infrastructure.Calendar;
using Shouldly;

namespace QubaGarden.Integration.Tests;

/// <summary>Platformanın oxuduğu ünvan — bazasız, saxta oxuyucularla.</summary>
public sealed class CalendarFeedEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Token = "duzgun-token";

    private static readonly DateOnly Start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);

    private readonly ApiFactory _factory = factory;

    private sealed class Listings(bool synced) : IChannelListingReader
    {
        private readonly ChannelListing _booking = Create(synced);

        private static ChannelListing Create(bool synced)
        {
            var listing = ChannelListing.Create(Channel.Booking, UnitId.Floor1, "b", DateTimeOffset.UtcNow);
            if (synced)
            {
                listing.MarkSyncSucceeded(DateTimeOffset.UtcNow);
            }

            return listing;
        }

        public Task<ChannelListing?> FindByExportTokenAsync(string token, CancellationToken cancellationToken) =>
            Task.FromResult(token == Token ? _booking : null);

        public Task<IReadOnlyList<ChannelListing>> GetActiveAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ChannelListing>>([_booking]);
    }

    private sealed class Blocks : IBlockReader
    {
        public Task<IReadOnlyList<CalendarBlock>> GetBlocksAsync(
            IReadOnlyCollection<UnitId> units, DateRange window, CancellationToken cancellationToken)
        {
            IReadOnlyList<CalendarBlock> blocks =
            [
                Block(UnitId.Floor1, 0, Channel.Vrbo),
                Block(UnitId.Floor1, 5, Channel.Booking),
                Block(UnitId.WholeHouse, 10, Channel.Airbnb),
            ];
            return Task.FromResult(blocks);
        }

        private static CalendarBlock Block(UnitId unit, int offset, Channel channel) =>
            CalendarBlock.CreateImported(
                unit,
                new DateRange(Start.AddDays(offset), Start.AddDays(offset + 2)),
                channel,
                $"u{offset}",
                DateTimeOffset.UtcNow);
    }

    private async Task<HttpResponseMessage> GetAsync(string path, bool synced = true)
    {
        await using var host = _factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddScoped<IChannelListingReader>(_ => new Listings(synced));
            services.AddScoped<IBlockReader, Blocks>();
        }));
        using var client = host.CreateClient();
        return await client.GetAsync(new Uri(path, UriKind.Relative));
    }

    [Fact]
    public async Task Booking_basqa_platformalarin_gunlerini_alir_ozununkunu_almir()
    {
        using var response = await GetAsync($"/ical/floor1.ics?token={Token}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/calendar");

        // Öz parser-imiz oxuya bilirsə, format etibarlıdır.
        var events = new IcsParser().Parse(await response.Content.ReadAsStringAsync());
        events.Select(e => e.Range.Start).ShouldBe([Start, Start.AddDays(10)]);
        events[0].Range.End.ShouldBe(Start.AddDays(2));
    }

    [Theory]
    [InlineData("/ical/floor1.ics")]
    [InlineData("/ical/floor1.ics?token=")]
    [InlineData("/ical/floor1.ics?token=sehv")]
    [InlineData("/ical/floor2.ics?token=" + Token)]
    [InlineData("/ical/yoxdur.ics?token=" + Token)]
    public async Task Sehv_link_eyni_404_alir(string path)
    {
        using var response = await GetAsync(path);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Butun_platformalar_oxunmayibsa_natamam_teqvim_verilmir()
    {
        using var response = await GetAsync($"/ical/floor1.ics?token={Token}", synced: false);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Baza_islemirse_bos_teqvim_yox_xeta_qaytarilir()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri($"/ical/floor1.ics?token={Token}", UriKind.Relative));

        ((int)response.StatusCode).ShouldBeGreaterThanOrEqualTo(500);
    }
}
