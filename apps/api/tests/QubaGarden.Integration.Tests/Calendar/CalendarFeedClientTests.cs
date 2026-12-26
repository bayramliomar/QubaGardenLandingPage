using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;
using QubaGarden.Infrastructure;
using Shouldly;

namespace QubaGarden.Integration.Tests.Calendar;

/// <summary>
/// Feed klienti DI-dakı real quruluşla yoxlanılır; yalnız şəbəkə təbəqəsi saxtadır.
/// </summary>
public sealed class CalendarFeedClientTests
{
    private const string Secret = "gizli-token-123";
    private const string GoodUrl = $"https://www.airbnb.com/calendar/ical/{Secret}.ics?s={Secret}";
    private const string Calendar = "BEGIN:VCALENDAR\r\nVERSION:2.0\r\nEND:VCALENDAR\r\n";

    /// <summary>Tipli klientin adı — DI onu interfeysin adı ilə qeyd edir.</summary>
    private const string ClientName = nameof(ICalendarFeedClient);

    private sealed class StubHandler(Func<int, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(++Calls));
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider, ILogger
    {
        public List<string> Messages { get; } = [];

        public List<string> Errors { get; } = [];

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add($"{formatter(state, exception)} {exception}");
            if (logLevel >= LogLevel.Error)
            {
                Errors.Add(Messages[^1]);
            }
        }

        public void Dispose()
        {
        }
    }

    private static HttpResponseMessage Ok(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body) };

    private static HttpResponseMessage Unavailable()
    {
        var response = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        // Retry gözləməsi sıfırdır — test real saniyələri gözləməsin.
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.Zero);
        return response;
    }

    private static ServiceProvider Services(
        string? url, HttpMessageHandler? handler = null, ILoggerProvider? logs = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Channels:Airbnb:Whole:ImportUrl"] = url })
            .Build());
        services.AddLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Trace);
            if (logs is not null)
            {
                logging.AddProvider(logs);
            }
        });
        services.AddCalendarFeeds();

        if (handler is not null)
        {
            services.AddHttpClient(ClientName).ConfigurePrimaryHttpMessageHandler(() => handler);
        }

        return services.BuildServiceProvider();
    }

    private static async Task<string> FetchAsync(
        ServiceProvider services, CancellationToken cancellationToken = default)
    {
        var listing = ChannelListing.Create(Channel.Airbnb, UnitId.WholeHouse, "x", DateTimeOffset.UnixEpoch);
        return await services.GetRequiredService<ICalendarFeedClient>().FetchAsync(listing, cancellationToken);
    }

    [Fact]
    public async Task Tam_teqvim_qaytarilir()
    {
        using var handler = new StubHandler(_ => Ok(Calendar));
        await using var services = Services(GoodUrl, handler);

        (await FetchAsync(services)).ShouldBe(Calendar);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("sehv-link")]
    [InlineData($"http://www.airbnb.com/{Secret}")]
    [InlineData($"https://www.airbnb.com:8443/{Secret}")]
    [InlineData($"https://evil.example/{Secret}")]
    [InlineData($"https://www.airbnb.com.evil.example/{Secret}")]
    [InlineData($"https://www.airbnb.com@evil.example/{Secret}")]
    public async Task Icazesiz_unvana_sorgu_getmir(string? url)
    {
        using var handler = new StubHandler(_ => Ok(Calendar));
        await using var services = Services(url, handler);

        var error = await Should.ThrowAsync<InvalidOperationException>(() => FetchAsync(services));

        handler.Calls.ShouldBe(0);
        error.Message.ShouldContain("Channels:Airbnb:Whole:ImportUrl");
        error.ToString().ShouldNotContain(Secret);
    }

    [Fact]
    public async Task Muveqqeti_xetadan_sonra_yeniden_cehd_edilir()
    {
        using var handler = new StubHandler(call => call < 3 ? Unavailable() : Ok(Calendar));
        await using var services = Services(GoodUrl, handler);

        (await FetchAsync(services)).ShouldBe(Calendar);
        handler.Calls.ShouldBe(3);
    }

    /// <summary>İlk cəhd cavabsız qalır, ikincisi alınır. Real 10 saniyəlik hədd gözlənilir.</summary>
    private sealed class SlowOnceHandler : HttpMessageHandler
    {
        private int _calls;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (++_calls == 1)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return Ok(Calendar);
        }
    }

    [Fact]
    public async Task Bir_cehdin_gecikmesi_xeta_kimi_yazilmir()
    {
        using var handler = new SlowOnceHandler();
        using var logs = new CapturingLoggerProvider();
        await using var services = Services(GoodUrl, handler, logs);

        (await FetchAsync(services)).ShouldBe(Calendar);

        logs.Messages.ShouldContain(message => message.Contains("OnTimeout"));
        logs.Errors.ShouldBeEmpty();
    }

    [Fact]
    public async Task Uc_tekrardan_sonra_xeta_verilir()
    {
        using var handler = new StubHandler(_ => Unavailable());
        await using var services = Services(GoodUrl, handler);

        await Should.ThrowAsync<HttpRequestException>(() => FetchAsync(services));
        handler.Calls.ShouldBe(4, "ilk cəhd + üç təkrar");
    }

    [Theory]
    [InlineData(HttpStatusCode.Redirect)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.NoContent)]
    public async Task HTTP_200_olmayan_cavab_xetadir(HttpStatusCode status)
    {
        using var handler = new StubHandler(_ => new HttpResponseMessage(status));
        await using var services = Services(GoodUrl, handler);

        await Should.ThrowAsync<HttpRequestException>(() => FetchAsync(services));
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html>Giriş</html>")]
    [InlineData("BEGIN:VCALENDAR\r\nBEGIN:VEVENT\r\n")]
    public async Task Natamam_cavab_bos_teqvim_sayilmir(string body)
    {
        using var handler = new StubHandler(_ => Ok(body));
        await using var services = Services(GoodUrl, handler);

        await Should.ThrowAsync<FormatException>(() => FetchAsync(services));
    }

    [Fact]
    public async Task Vaxt_bitmesi_proqramin_dayanmasi_kimi_gorunmur()
    {
        using var handler = new StubHandler(_ => throw new TaskCanceledException());
        await using var services = Services(GoodUrl, handler);

        await Should.ThrowAsync<TimeoutException>(() => FetchAsync(services));
    }

    [Fact]
    public async Task Dayandirma_oldugu_kimi_otururlur()
    {
        using var handler = new StubHandler(_ => Ok(Calendar));
        await using var services = Services(GoodUrl, handler);

        await Should.ThrowAsync<OperationCanceledException>(
            () => FetchAsync(services, new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task Feed_unvani_loga_ve_xetaya_dusmur()
    {
        using var logs = new CapturingLoggerProvider();
        using var handler = new StubHandler(_ => Unavailable());
        await using var services = Services(GoodUrl, handler, logs);

        var error = await Should.ThrowAsync<HttpRequestException>(() => FetchAsync(services));

        error.ToString().ShouldNotContain(Secret);
        logs.Messages.ShouldNotBeEmpty("retry log-u yazılmalıdır, əks halda test heç nə yoxlamır");
        logs.Messages.ShouldAllBe(message => !message.Contains(Secret));
    }

    [Fact]
    public async Task Redirect_izlenilmir()
    {
        await using var services = Services(GoodUrl);

        var handler = services.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(ClientName);
        while (handler is DelegatingHandler { InnerHandler: { } inner })
        {
            handler = inner;
        }

        handler.ShouldBeOfType<SocketsHttpHandler>().AllowAutoRedirect.ShouldBeFalse();
    }
}
