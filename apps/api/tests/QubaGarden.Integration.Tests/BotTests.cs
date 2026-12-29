using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Bot;
using QubaGarden.Domain.Channels;
using QubaGarden.Infrastructure;
using Shouldly;

namespace QubaGarden.Integration.Tests;

/// <summary>Telegram botu — real şəbəkəsiz.</summary>
public sealed class BotTests
{
    internal const long Owner = 42;

    private const string Token = "123456:yalniz-test-ucun-bot-acari";

    private static readonly Uri PanelLink = new("https://panel.misal.az/e/gizli/");

    internal sealed class Messenger : IBotMessenger
    {
        private readonly Queue<IncomingMessage> _incoming = new();
        private long _next;

        public List<(long To, string Text)> Sent { get; } = [];

        public List<long> Deleted { get; } = [];

        /// <summary>Bütün mesajlar işlənib və bot yenidən gözləyir.</summary>
        public TaskCompletionSource Idle { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Receive(long sender, string text, bool isPrivate = true, DateTimeOffset? at = null) =>
            _incoming.Enqueue(new IncomingMessage(++_next, sender, isPrivate, text, at ?? DateTimeOffset.UtcNow));

        public Task<string> GetUsernameAsync(CancellationToken cancellationToken) => Task.FromResult("misal_bot");

        public async Task<IReadOnlyList<IncomingMessage>> ReceiveAsync(long offset, TimeSpan wait, CancellationToken cancellationToken)
        {
            if (_incoming.TryDequeue(out var message))
            {
                return [message];
            }

            if (wait > TimeSpan.Zero)
            {
                Idle.TrySetResult();
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return [];
        }

        public Task<long> SendAsync(long recipientId, string text, CancellationToken cancellationToken)
        {
            Sent.Add((recipientId, text));
            return Task.FromResult((long)Sent.Count);
        }

        public List<IReadOnlyList<BotButton>> Buttons { get; } = [];

        public List<string> Acknowledged { get; } = [];

        public IReadOnlyList<string> Labels { get; private set; } = [];

        public void Press(long sender, string command, DateTimeOffset? sentAt = null) =>
            _incoming.Enqueue(new IncomingMessage(++_next, sender, IsPrivate: true, command, sentAt ?? DateTimeOffset.UtcNow, $"basma-{_next}"));

        public Task<long> SendMenuAsync(long recipientId, string text, IReadOnlyList<string> labels, CancellationToken cancellationToken)
        {
            Labels = labels;
            return SendAsync(recipientId, text, cancellationToken);
        }

        public Task AcknowledgeAsync(string buttonId, CancellationToken cancellationToken)
        {
            Acknowledged.Add(buttonId);
            return buttonId == "basma-1" ? throw new BotMessengerException("köhnə") : Task.CompletedTask;
        }

        public Task<long> SendAsync(
            long recipientId, string text, IReadOnlyList<BotButton> buttons, CancellationToken cancellationToken)
        {
            Buttons.Add(buttons);
            return SendAsync(recipientId, text, cancellationToken);
        }

        public Task<bool> ReplaceFileAsync(
            long recipientId, long messageId, string name, Stream content, string caption, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<long> SendFileAsync(long recipientId, string name, Stream content, string caption, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public (long To, IReadOnlyList<BotCommand> Commands)? Menu { get; private set; }

        public Task SetCommandsAsync(long recipientId, IReadOnlyList<BotCommand> commands, CancellationToken cancellationToken)
        {
            Menu = (recipientId, commands);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(long recipientId, long messageId, CancellationToken cancellationToken)
        {
            Deleted.Add(messageId);
            return Task.CompletedTask;
        }
    }

    private sealed class Stub(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public Uri? Address { get; private set; }

        public string Request { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Address = request.RequestUri;
            Request = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private static IConfiguration Configure(params (string Key, string Value)[] settings) =>
        new ConfigurationBuilder().AddInMemoryCollection(settings.ToDictionary(s => s.Key, s => (string?)s.Value)).Build();

    private static ServiceProvider CreateTelegram(Stub stub) => new ServiceCollection()
        .AddSingleton(Configure(("Telegram:Token", Token)))
        .AddTelegram()
        .AddHttpClient(nameof(IBotMessenger)).ConfigurePrimaryHttpMessageHandler(() => stub).Services
        .BuildServiceProvider();

    internal static async Task RunAsync(Messenger messenger, TimeSpan linkLifetime, Action<IServiceCollection>? configure = null)
    {
        var collection = new ServiceCollection();
        configure?.Invoke(collection);
        await using var services = collection.BuildServiceProvider();
        using var worker = new CommandWorker(
            messenger, services.GetRequiredService<IServiceScopeFactory>(),
            new BotOptions(Owner, PanelLink, "yoxdur", linkLifetime), TimeProvider.System, NullLogger<CommandWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await messenger.Idle.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await worker.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Link_yalniz_sahibkara_gedir_ve_bot_dayananda_da_silinir()
    {
        var messenger = new Messenger();
        messenger.Receive(7, "/link");
        messenger.Receive(Owner, "/link", isPrivate: false);
        messenger.Receive(Owner, "/link", at: DateTimeOffset.UtcNow.AddHours(-1));
        messenger.Receive(Owner, "/link");

        await RunAsync(messenger, TimeSpan.FromHours(1));

        var (to, text) = messenger.Sent.ShouldHaveSingleItem();
        to.ShouldBe(Owner);
        text.ShouldStartWith(PanelLink.ToString());
        messenger.Deleted.ShouldBe([1]);
    }

    [Fact]
    public async Task Basqa_soze_linksiz_komek_gelir()
    {
        var messenger = new Messenger();
        messenger.Receive(Owner, "salam");

        await RunAsync(messenger, TimeSpan.FromHours(1));

        var text = messenger.Sent.ShouldHaveSingleItem().Text;
        text.ShouldNotContain("/");
        messenger.Labels.Count.ShouldBe(7);
        messenger.Labels.ShouldAllBe(label => text.Contains(label));

        // Əvvəlki "/" siyahısı silinir.
        messenger.Menu!.Value.To.ShouldBe(Owner);
        messenger.Menu.Value.Commands.ShouldBeEmpty();
    }

    [Fact]
    public async Task Menyu_duymesi_emri_icra_edir()
    {
        var messenger = new Messenger();
        messenger.Receive(7, "🔗 Panelin linki");
        messenger.Receive(Owner, "🔗 Panelin linki");

        await RunAsync(messenger, TimeSpan.FromHours(1));

        messenger.Sent.ShouldHaveSingleItem().Text.ShouldStartWith(PanelLink.ToString());
    }

    [Fact]
    public async Task Mesajin_altindaki_duyme_gec_basilsa_da_islyir_yad_adamda_yox()
    {
        var messenger = new Messenger();
        var yesterday = DateTimeOffset.UtcNow.AddDays(-1);
        messenger.Press(Owner, "/beh_1001", yesterday);
        messenger.Press(7, "/beh_1001");
        messenger.Press(Owner, "/he_1", yesterday);

        await RunAsync(messenger, TimeSpan.FromHours(1));

        // Baza qoşulmayıb: cavabın gəlməsi əmrin tanındığını göstərir.
        messenger.Sent.ShouldBe([(Owner, "🛑 Alınmadı: baza cavab vermir."), (Owner, "🛑 Alınmadı: baza cavab vermir.")]);
        messenger.Acknowledged.ShouldBe(["basma-1", "basma-3"]);
    }

    [Fact]
    public async Task Basilan_duyme_basanin_adi_ile_gelir()
    {
        using var stub = new Stub(HttpStatusCode.OK, """
            {"ok":true,"result":[{"update_id":5,"callback_query":{"id":"77","from":{"id":42},"data":"/beh_1001",
            "message":{"message_id":9,"date":1798531200,"from":{"id":1},"chat":{"id":42,"type":"private"}}}}]}
            """);
        await using var services = CreateTelegram(stub);

        var message = (await services.GetRequiredService<IBotMessenger>().ReceiveAsync(0, TimeSpan.Zero, CancellationToken.None)).ShouldHaveSingleItem();

        (message.UpdateId, message.SenderId, message.IsPrivate, message.Text, message.ButtonId).ShouldBe((5, Owner, true, "/beh_1001", "77"));
        stub.Request.ShouldContain("callback_query");
    }

    [Fact]
    public async Task Menyu_yazi_xanasinin_altinda_qalir()
    {
        using var stub = new Stub(HttpStatusCode.OK, """{"ok":true,"result":{"message_id":9}}""");
        await using var services = CreateTelegram(stub);

        await services.GetRequiredService<IBotMessenger>().SendMenuAsync(Owner, "salam", ["a", "b", "c"], CancellationToken.None);

        stub.Request.ShouldContain("""
            "reply_markup":{"keyboard":[[{"text":"a"},{"text":"b"}],[{"text":"c"}]],"is_persistent":true,"resize_keyboard":true}
            """);
    }

    [Theory]
    [InlineData("/beh_1001")]
    [InlineData("/close 1001")]
    [InlineData("/he_1")]
    [InlineData("/bookings")]
    [InlineData("/income")]
    public async Task Baza_sonende_rezervasiya_emri_cavabsiz_qalmir(string command)
    {
        var messenger = new Messenger();
        messenger.Receive(7, command);
        messenger.Receive(Owner, command);

        await RunAsync(messenger, TimeSpan.FromHours(1));

        messenger.Sent.ShouldHaveSingleItem().ShouldBe((Owner, "🛑 Alınmadı: baza cavab vermir."));
    }

    [Fact]
    public async Task Hesab_yalniz_serverin_kodu_ile_baglanir()
    {
        var messenger = new Messenger();
        messenger.Receive(7, "/start");
        messenger.Receive(7, "/start 00000000000000000000000000000000");
        using var screen = new CodeReader(code => messenger.Receive(Owner, $"/start {code}"));
        using var result = new StringWriter();

        (await new Pairing(messenger, TimeProvider.System).RunAsync(screen, result)).ShouldBe(0);

        result.ToString().Trim().ShouldBe($"{Owner}");
        messenger.Sent.ShouldHaveSingleItem().To.ShouldBe(Owner);
    }

    /// <summary>Ekrandakı linkdən kodu götürür — insanın linkə basması kimi.</summary>
    private sealed class CodeReader(Action<string> onCode) : StringWriter
    {
        public override Task WriteLineAsync(string? value)
        {
            onCode(value!.Split("start=")[1].Trim());
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Duymeler_mesajin_altinda_linkle_gedir()
    {
        using var stub = new Stub(HttpStatusCode.OK, """{"ok":true,"result":{"message_id":9}}""");
        await using var services = CreateTelegram(stub);

        (await services.GetRequiredService<IBotMessenger>().SendAsync(
            Owner, "salam", [new LinkButton("VRBO", new Uri("https://misal.az/a?b=1")), new ActionButton("Hə", "/he_1")], CancellationToken.None)).ShouldBe(9);

        stub.Request.ShouldContain("\"reply_markup\":{\"inline_keyboard\":[[{\"text\":\"VRBO\",\"url\":\"https://misal.az/a?b=1\"}],[{\"text\":\"H\\u0259\",\"callback_data\":\"/he_1\"}]]}");
        stub.Request.ShouldContain("\"is_disabled\":true");
    }

    [Fact]
    public void Yenileme_sehifeleri_botun_oz_ayarindan_oxunur()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "../../../../../src/QubaGarden.Bot/appsettings.json");

        var pages = RefreshPages.Read(new ConfigurationBuilder().AddJsonFile(Path.GetFullPath(file)).Build());

        pages.Select(page => (page.Channel, page.Units.Count)).ShouldBe(
            [(Channel.Airbnb, 1), (Channel.Airbnb, 1), (Channel.Booking, 2), (Channel.Vrbo, 1)]);
        Should.Throw<InvalidOperationException>(() => RefreshPages.Read(Configure()));
    }

    [Fact]
    public async Task Mesaj_onizlemesiz_gedir()
    {
        using var stub = new Stub(HttpStatusCode.OK, """{"ok":true,"result":{"message_id":9}}""");
        await using var services = CreateTelegram(stub);

        (await services.GetRequiredService<IBotMessenger>().SendAsync(Owner, "salam", CancellationToken.None)).ShouldBe(9);

        stub.Address!.Host.ShouldBe("api.telegram.org");
        stub.Request.ShouldContain("\"link_preview_options\":{\"is_disabled\":true}");
    }

    [Fact]
    public async Task En_yeni_hazir_nusxe_fayl_kimi_sessiz_gedir()
    {
        var path = Directory.CreateTempSubdirectory("qg-backups-").FullName;
        try
        {
            await File.WriteAllTextAsync(Path.Combine(path, "qubagarden-20261228-000000.backup"), "köhnə");
            await File.WriteAllTextAsync(Path.Combine(path, "qubagarden-20270104-000000.backup"), "kilidli məzmun");
            await File.WriteAllTextAsync(Path.Combine(path, "qubagarden-20270111-000000.backup.part"), "yarımçıq");
            using var stub = new Stub(HttpStatusCode.OK, """{"ok":true,"result":{"message_id":9}}""");
            await using var services = new ServiceCollection()
                .AddSingleton(Configure(("Telegram:Token", Token), ("Bot:BackupsPath", path)))
                .AddTelegram()
                .AddHttpClient(nameof(IBotMessenger)).ConfigurePrimaryHttpMessageHandler(() => stub).Services
                .AddAlerts()
                .AddSingleton(TimeProvider.System)
                .AddSingleton<SendBackup>()
                .BuildServiceProvider();

            var state = await services.GetRequiredService<SendBackup>().ExecuteAsync(null, Owner);

            state.LastName.ShouldBe("qubagarden-20270104-000000.backup");
            stub.Address!.Host.ShouldBe("api.telegram.org");
            stub.Address.AbsolutePath.ShouldEndWith("/sendDocument");
            stub.Request.ShouldContain("kilidli məzmun");
            stub.Request.ShouldContain("filename=qubagarden-20270104-000000.backup");
            stub.Request.ShouldContain("name=disable_notification");
            stub.Request.ShouldContain($"{Owner}");
        }
        finally
        {
            Directory.Delete(path, recursive: true);
        }
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, true)]
    [InlineData(HttpStatusCode.BadRequest, false)]
    public async Task Kohne_mesajdaki_fayl_evez_olunur(HttpStatusCode status, bool isReplaced)
    {
        using var stub = new Stub(status, """{"ok":true,"result":{"message_id":9}}""");
        await using var services = CreateTelegram(stub);
        using var content = new MemoryStream("yeni"u8.ToArray());

        (await services.GetRequiredService<IBotMessenger>()
            .ReplaceFileAsync(Owner, 9, "b.backup", content, "izah", CancellationToken.None)).ShouldBe(isReplaced);

        stub.Address!.AbsolutePath.ShouldEndWith("/editMessageMedia");
        stub.Request.ShouldContain("""{"type":"document","media":"attach://document","caption":"izah"}""");
        stub.Request.ShouldContain("name=document; filename=b.backup");
    }

    [Fact]
    public async Task Menyunu_yalniz_sahibkar_gorur()
    {
        using var stub = new Stub(HttpStatusCode.OK, """{"ok":true,"result":true}""");
        await using var services = CreateTelegram(stub);

        await services.GetRequiredService<IBotMessenger>()
            .SetCommandsAsync(Owner, [new BotCommand("stats", "Statistika")], CancellationToken.None);

        stub.Address!.AbsolutePath.ShouldEndWith("/setMyCommands");
        stub.Request.ShouldBe("""{"commands":[{"command":"stats","description":"Statistika"}],"scope":{"type":"chat","chat_id":42}}""");
    }

    [Fact]
    public async Task Bot_acari_xetada_gorunmur()
    {
        using var stub = new Stub(HttpStatusCode.Unauthorized, "{}");
        await using var services = CreateTelegram(stub);

        var error = await Should.ThrowAsync<BotMessengerException>(
            () => services.GetRequiredService<IBotMessenger>().GetUsernameAsync(CancellationToken.None));

        error.ToString().ShouldNotContain(Token);
        error.Message.ShouldContain("401");
    }

    [Fact]
    public async Task Qubinin_aciq_olmasi_yalniz_bu_serverden_sorusulur()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var site = builder.Build();
        site.MapGet("/v1/chat", () => Results.Ok(new { Enabled = true }));
        site.MapGet("/v1/offer", () => Results.Ok(new { Enabled = false }));
        await site.StartAsync();
        var address = site.Urls.Single();

        async Task<IReadOnlyDictionary<string, bool?>> AskAsync(params (string Key, string Value)[] features)
        {
            await using var services = new ServiceCollection().AddSingleton(Configure(features)).AddAlerts().BuildServiceProvider();
            return await services.GetRequiredService<IServiceProbe>().GetFeaturesAsync(CancellationToken.None);
        }

        var states = await AskAsync(
            ("Bot:Features:chat", $"{address}/v1/chat"), ("Bot:Features:offer", $"{address}/v1/offer"), ("Bot:Features:yox", $"{address}/v1/yox"));

        states["chat"].ShouldBe(true);
        states["offer"].ShouldBe(false);
        states["yox"].ShouldBeNull();
        await Should.ThrowAsync<InvalidOperationException>(() => AskAsync(("Bot:Features:chat", "https://misal.az/v1/chat")));
    }

    [Fact]
    public async Task Xeta_bota_unvansiz_ve_tokensiz_catir()
    {
        var path = Directory.CreateTempSubdirectory("qg-errors-").FullName;
        try
        {
            var configuration = Configure(("Errors:Path", path));
            await using var services = new ServiceCollection()
                .AddSingleton(configuration)
                .AddLogging(logging => logging.AddErrorReports(configuration, "worker"))
                .AddAlerts()
                .BuildServiceProvider();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("test");

            var error = new InvalidOperationException("https://www.airbnb.com/ical/1.ics?s=abc açar 0a1b2c3d4e5f60718293a4b5c6");
            logger.Log(LogLevel.Warning, default, "bu getmir", error, (text, _) => text);
            logger.Log(LogLevel.Error, default, "Oxunmadı", error, (text, _) => text);

            var errors = services.GetRequiredService<IErrorReports>();
            var report = (await errors.GetPendingAsync(CancellationToken.None)).ShouldHaveSingleItem();
            report.Service.ShouldBe("worker");
            report.Text.ShouldBe("Oxunmadı\nInvalidOperationException: [ünvan] açar [gizli]");

            errors.Remove([report]);
            (await errors.GetPendingAsync(CancellationToken.None)).ShouldBeEmpty();
        }
        finally
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
