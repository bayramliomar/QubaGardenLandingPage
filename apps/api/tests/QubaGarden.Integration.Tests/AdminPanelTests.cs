using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using OtpNet;
using QubaGarden.Admin;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Admin;
using QubaGarden.Application.Visits;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Chat;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Content;
using QubaGarden.Domain.Units;
using QubaGarden.Infrastructure;
using QubaGarden.Infrastructure.Persistence;
using Shouldly;

namespace QubaGarden.Integration.Tests;

/// <summary>Panelin ayrıca test bazası — bir dəfə sıfırdan qurulur.</summary>
public sealed class AdminDatabase : IAsyncLifetime
{
    // Ünvan qəsdən sabitdir: baza silinir, konfiqurasiyadan oxunsaydı real baza silinə bilərdi.
    internal const string OwnerConnectionString =
        "Host=localhost;Port=5432;Database=qubagarden_admin_test;Username=qubagarden;Password=localdev";

    /// <summary>Panel serverdəki kimi məhdud istifadəçi ilə işləyir.</summary>
    internal const string ConnectionString = OwnerConnectionString + ";Options=-c role=qubagarden-admin";

    internal const string BotConnectionString = OwnerConnectionString + ";Options=-c role=qubagarden-bot";

    internal static QubaGardenDbContext CreateContext(string connectionString = OwnerConnectionString) =>
        new(new DbContextOptionsBuilder<QubaGardenDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__migrations"))
            .Options);

    public Task InitializeAsync() => CreateAsync(OwnerConnectionString);

    /// <summary>Bazanı silib serverdəki istifadəçi və icazələrlə qurur.</summary>
    internal static async Task CreateAsync(string connectionString)
    {
        await using var context = CreateContext(connectionString);
        await context.Database.EnsureDeletedAsync();
        await context.Database.MigrateAsync();
        await context.Database.ExecuteSqlRawAsync(
            """
            do $$ begin
              if not exists (select 1 from pg_roles where rolname = 'qubagarden-admin') then
                create role "qubagarden-admin";
              end if;
              if not exists (select 1 from pg_roles where rolname = 'qubagarden-bot') then
                create role "qubagarden-bot";
              end if;
            -- İstifadəçilər bütün bazalar üçün birdir, onu paralel test indicə yarada bilər.
            exception when duplicate_object or unique_violation then null;
            end $$
            """);
        foreach (var file in new[] { "admin-access.sql", "bot-access.sql" })
        {
            await context.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, file)));
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

/// <summary>Panel real HTTP və real Postgres ilə. <c>docker compose up -d</c> tələb edir.</summary>
public sealed class AdminPanelTests : IClassFixture<AdminDatabase>, IAsyncLifetime
{
    private const string Password = "yalniz-test-ucun-sifre";

    private static readonly JsonSerializerOptions Readable = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly DateOnly Start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30);

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, .. new byte[60]];

    private readonly string _mediaPath = Path.Combine(Path.GetTempPath(), $"qg-media-{Guid.NewGuid():N}");

    private WebApplicationFactory<AdminHost> _factory = null!;

    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _factory = new WebApplicationFactory<AdminHost>().WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:Postgres", AdminDatabase.ConnectionString);
            host.UseSetting("Media:LocalPath", _mediaPath);
        });

        _client = CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        if (Directory.Exists(_mediaPath))
        {
            Directory.Delete(_mediaPath, recursive: true);
        }
    }

    /// <summary>https: cookie <c>Secure</c>-dur.</summary>
    private HttpClient CreateClient()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add("X-Admin-Request", "1");
        // Hər client ayrı ünvandandır: blok bazada qalır və başqa testlərə keçməməlidir.
        client.DefaultRequestHeaders.Add("X-Forwarded-For", new IPAddress([10, .. RandomNumberGenerator.GetBytes(3)]).ToString());
        return client;
    }

    private static Uri Api(string path) => new($"/api/v1/{path}", UriKind.Relative);

    private async Task<T> UseSetupAsync<T>(Func<AdminSetup, Task<T>> action)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<AdminSetup>());
    }

    private async Task<HttpStatusCode> PostAsync(string path, object body, HttpClient? client = null)
    {
        using var response = await (client ?? _client).PostAsJsonAsync(Api(path), body);
        return response.StatusCode;
    }

    private static string CodeOf(string secret, int stepsAhead = 0) =>
        new Totp(Base32Encoding.ToBytes(secret)).ComputeTotp(DateTime.UtcNow.AddSeconds(30 * stepsAhead));

    /// <summary>Hesabı qurur; Authenticator açarını və ehtiyat kodları qaytarır.</summary>
    private async Task<(string Secret, string[] Recovery)> SetUpAsync()
    {
        var token = await UseSetupAsync(setup => setup.CreateLinkTokenAsync());
        var secret = (await UseSetupAsync(setup => setup.GetTotpSecretAsync(token)))!;
        var recovery = await UseSetupAsync(setup => setup.CompleteAsync(token, Password, CodeOf(secret)));
        return (secret, [.. recovery!]);
    }

    private async Task SignInAsync()
    {
        var (_, recovery) = await SetUpAsync();
        (await PostAsync("session", new { password = Password, code = recovery[0] })).ShouldBe(HttpStatusCode.NoContent);
    }

    private async Task<JsonElement> GetJsonAsync(string path) => await _client.GetFromJsonAsync<JsonElement>(Api(path));

    private async Task<JsonElement> SectionAsync(string key) =>
        (await GetJsonAsync("content")).EnumerateArray().Single(s => s.GetProperty("key").GetString() == key);

    [Theory]
    [InlineData("GET", "session")]
    [InlineData("GET", "content")]
    [InlineData("GET", "content/hero/previous")]
    [InlineData("PUT", "content/hero")]
    [InlineData("GET", "texts")]
    [InlineData("GET", "texts/hero/previous")]
    [InlineData("PUT", "texts/hero")]
    [InlineData("POST", "media")]
    [InlineData("GET", "calendar?from=2027-01-01&to=2027-02-01")]
    [InlineData("POST", "calendar/preview")]
    [InlineData("POST", "calendar/close")]
    [InlineData("POST", "calendar/open")]
    [InlineData("POST", "calendar/undo")]
    [InlineData("GET", "history")]
    [InlineData("GET", "assistant")]
    [InlineData("PUT", "assistant/notes")]
    [InlineData("GET", "stats?days=7")]
    [InlineData("GET", "stats/visits?days=7")]
    [InlineData("DELETE", "sessions")]
    public async Task Girissiz_hec_bir_unvan_acilmir(string method, string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), Api(path));
        if (method is "PUT" or "POST")
        {
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        }

        using var response = await _client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Link_ile_qurulur_authenticator_kodu_ile_girilir()
    {
        var token = await UseSetupAsync(setup => setup.CreateLinkTokenAsync());

        using var begin = await _client.PostAsJsonAsync(Api("setup"), new { token });
        var secret = (await begin.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("secret").GetString()!;

        (await PostAsync("setup/complete", new { token, password = "qisa", code = CodeOf(secret) }))
            .ShouldBe(HttpStatusCode.BadRequest);
        (await PostAsync("setup/complete", new { token, password = Password, code = CodeOf(secret) }))
            .ShouldBe(HttpStatusCode.OK);

        // Link birdəfəlikdir.
        (await PostAsync("setup", new { token })).ShouldBe(HttpStatusCode.NotFound);

        using var signIn = await _client.PostAsJsonAsync(Api("session"), new { password = Password, code = CodeOf(secret, 1) });
        signIn.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var cookie = signIn.Headers.GetValues("Set-Cookie").Single();
        cookie.ShouldContain("httponly");
        cookie.ShouldContain("secure");
        cookie.ShouldContain("samesite=strict");

        using var session = await _client.GetAsync(Api("session"));
        session.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Sifre_tek_basina_kifayet_deyil_ve_islenmis_kod_ikinci_defe_kecmir()
    {
        var (secret, recovery) = await SetUpAsync();

        (await PostAsync("session", new { password = Password, code = "000000" })).ShouldBe(HttpStatusCode.Unauthorized);
        (await PostAsync("session", new { password = "basqa-bir-sifre", code = recovery[0] })).ShouldBe(HttpStatusCode.Unauthorized);

        var code = CodeOf(secret, 1);
        (await PostAsync("session", new { password = Password, code })).ShouldBe(HttpStatusCode.NoContent);
        (await PostAsync("session", new { password = Password, code })).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Muxtelif_unvanlardan_bes_sehv_hesabi_baglayir()
    {
        var (_, recovery) = await SetUpAsync();

        for (var i = 0; i < 5; i++)
        {
            using var other = CreateClient();
            await PostAsync("session", new { password = "sehv", code = "000000" }, other);
        }

        (await PostAsync("session", new { password = Password, code = recovery[0] })).ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Uc_sehvden_sonra_unvana_panel_baglanir_basqasina_yox()
    {
        var (_, recovery) = await SetUpAsync();
        var wrong = new { password = "sehv", code = "000000" };

        async Task<string> FailAsync(HttpStatusCode expected)
        {
            using var response = await _client.PostAsJsonAsync(Api("session"), wrong);
            response.StatusCode.ShouldBe(expected);
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString()!;
        }

        (await FailAsync(HttpStatusCode.Unauthorized)).ShouldContain("2 cəhd qaldı");
        (await FailAsync(HttpStatusCode.Unauthorized)).ShouldContain("1 cəhd qaldı");
        (await FailAsync(HttpStatusCode.Forbidden)).ShouldContain("bağlandı");

        // Düzgün şifrə ilə də, səhifənin özü də.
        (await PostAsync("session", new { password = Password, code = recovery[0] })).ShouldBe(HttpStatusCode.NotFound);
        foreach (var path in new[] { "/", "/setup", "/api/v1/session" })
        {
            using var hidden = await _client.GetAsync(new Uri(path, UriKind.Relative));
            hidden.StatusCode.ShouldBe(HttpStatusCode.NotFound, path);
            (await hidden.Content.ReadAsStringAsync()).ShouldContain("<h1>404 Not Found</h1>");
        }

        using var other = CreateClient();
        (await PostAsync("session", new { password = Password, code = recovery[0] }, other)).ShouldBe(HttpStatusCode.NoContent);

        await using var scope = _factory.Services.CreateAsyncScope();
        var guard = scope.ServiceProvider.GetRequiredService<AddressGuard>();
        var address = IPAddress.Parse(_client.DefaultRequestHeaders.GetValues("X-Forwarded-For").Single());
        (await guard.UnblockAsync(address, "server")).ShouldBeTrue();
        (await guard.UnblockAsync(address, "server")).ShouldBeFalse();

        // Açıldıqdan sonra sayğac sıfırdan başlayır.
        (await FailAsync(HttpStatusCode.Unauthorized)).ShouldContain("2 cəhd qaldı");
    }

    [Fact]
    public async Task Ugurlu_giris_sehvlerin_sayini_sifirlayir()
    {
        var (_, recovery) = await SetUpAsync();
        var wrong = new { password = "sehv", code = "000000" };

        await PostAsync("session", wrong);
        await PostAsync("session", wrong);
        (await PostAsync("session", new { password = Password, code = recovery[0] })).ShouldBe(HttpStatusCode.NoContent);

        (await PostAsync("session", wrong)).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Basliqsiz_deyisiklik_sorgusu_redd_edilir()
    {
        await SignInAsync();
        _client.DefaultRequestHeaders.Remove("X-Admin-Request");

        (await PostAsync("calendar/close", new { unit = "floor1", start = Start, end = Start.AddDays(1) }))
            .ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tecili_baglama_aciq_girisi_de_kesir()
    {
        await SignInAsync();

        await UseSetupAsync(async setup =>
        {
            await setup.LockAsync();
            return true;
        });

        using var response = await _client.GetAsync(Api("content"));
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Yuklenen_sekil_karusele_qoyulur_ve_evvelki_hal_saxlanilir()
    {
        await SignInAsync();
        var before = await SectionAsync("floor1Gallery");
        before.GetProperty("media").GetArrayLength().ShouldBe(18);

        using var upload = await _client.PostAsync(Api("media"), new ByteArrayContent(Jpeg));
        var media = await upload.Content.ReadFromJsonAsync<JsonElement>();
        var id = media.GetProperty("id").GetGuid();

        using var file = await _client.GetAsync(new Uri(media.GetProperty("url").GetString()!, UriKind.Relative));
        (await file.Content.ReadAsByteArrayAsync()).ShouldBe(Jpeg);

        var version = before.GetProperty("version").GetInt32();
        using var saved = await _client.PutAsJsonAsync(Api("content/floor1Gallery"), new { version, mediaIds = new[] { id } });
        saved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SectionAsync("floor1Gallery")).GetProperty("media")[0].GetProperty("id").GetGuid().ShouldBe(id);
        (await GetJsonAsync("content/floor1Gallery/previous"))[0].GetProperty("media").GetArrayLength().ShouldBe(18);

        // Köhnə pəncərə yeni dəyişikliyin üstünə yaza bilmir.
        using var stale = await _client.PutAsJsonAsync(Api("content/floor1Gallery"), new { version, mediaIds = new[] { id } });
        stale.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Otagin_sekilleri_mertebenin_sekillerinden_secilir()
    {
        await SignInAsync();
        var gallery = (await SectionAsync("floor2Gallery")).GetProperty("media");
        var ids = new[] { gallery[3].GetProperty("id").GetGuid(), gallery[0].GetProperty("id").GetGuid() };
        var room = await SectionAsync("floor2Room6");
        room.GetProperty("media").GetArrayLength().ShouldBe(0);

        using var saved = await _client.PutAsJsonAsync(
            Api("content/floor2Room6"), new { version = room.GetProperty("version").GetInt32(), mediaIds = ids });

        saved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SectionAsync("floor2Room6")).GetProperty("media").EnumerateArray()
            .Select(media => media.GetProperty("id").GetGuid()).ShouldBe(ids);
    }

    [Fact]
    public async Task Videonun_hazirlanma_veziyyeti_gorunur()
    {
        await SignInAsync();
        var video = (await SectionAsync("about")).GetProperty("media")[0];
        video.GetProperty("sizes").GetArrayLength().ShouldBe(0);
        video.GetProperty("preview").ValueKind.ShouldBe(JsonValueKind.Null);
        var file = Path.Combine(_mediaPath, video.GetProperty("id").GetGuid().ToString("N"));

        // MP4 birinci hazır olur; WebM-lər bitməyibsə, video hələ hazırlanır.
        await File.WriteAllTextAsync(file + "-720.mp4", "x");
        (await SectionAsync("about")).GetProperty("media")[0].GetProperty("sizes").GetArrayLength().ShouldBe(0);

        await File.WriteAllTextAsync(file + "-480.webm", "x");
        video = (await SectionAsync("about")).GetProperty("media")[0];
        video.GetProperty("sizes")[0].GetInt32().ShouldBe(480);
        video.GetProperty("preview").GetString().ShouldEndWith("-480.webm");
        video.GetProperty("failed").GetBoolean().ShouldBeFalse();

        await File.WriteAllTextAsync(file + ".failed", string.Empty);
        (await SectionAsync("about")).GetProperty("media")[0].GetProperty("failed").GetBoolean().ShouldBeTrue();
    }

    [Theory]
    [InlineData("<!DOCTYPE html><script>alert(1)</script>")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'></svg>")]
    [InlineData("MZ\u0001\u0002\u0003 program program")]
    [InlineData("qisa")]
    public async Task Sekil_olmayan_fayl_qebul_edilmir(string content)
    {
        await SignInAsync();

        using var body = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        body.Headers.ContentType = new("image/jpeg");
        using var response = await _client.PostAsync(Api("media"), body);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        Directory.EnumerateFiles(_mediaPath).ShouldBeEmpty();
    }

    [Fact]
    public async Task Gun_baglanir_ve_acilir_amma_rezervasiyaya_toxunulmur()
    {
        await SignInAsync();

        await using (var context = AdminDatabase.CreateContext())
        {
            context.Blocks.Add(CalendarBlock.CreateImported(
                UnitId.Floor1, new DateRange(Start, Start.AddDays(2)), Channel.Airbnb, "uid", DateTimeOffset.UtcNow));
            var vrbo = await context.Listings.SingleAsync(listing => listing.Channel == Channel.Vrbo);
            context.PlatformClosures.Add(PlatformClosure.Create(vrbo.Id, new DateRange(Start.AddDays(1), Start.AddDays(3))));
            await context.SaveChangesAsync();
        }

        var reserved = new { unit = "floor1", start = Start, end = Start.AddDays(2) };
        var free = new { unit = "floor1", start = Start.AddDays(5), end = Start.AddDays(7) };

        (await PostAsync("calendar/open", reserved)).ShouldBe(HttpStatusCode.Conflict);
        (await PostAsync("calendar/close", free)).ShouldBe(HttpStatusCode.NoContent);

        var path = $"calendar?from={Start:yyyy-MM-dd}&to={Start.AddDays(20):yyyy-MM-dd}";
        var calendar = await GetJsonAsync(path);
        int Count(JsonElement json, string unit) => json.EnumerateArray()
            .Single(u => u.GetProperty("unit").GetString() == unit).GetProperty("blocks").GetArrayLength();

        Count(calendar, "floor1").ShouldBe(2);
        Count(calendar, "wholeHouse").ShouldBe(2);
        Count(calendar, "floor2").ShouldBe(0);
        // Rezervasiya ilə izah olunan gecə təkrar göstərilmir.
        var closure = calendar.EnumerateArray().Single(u => u.GetProperty("unit").GetString() == "floor1").GetProperty("closures")
            .EnumerateArray().ShouldHaveSingleItem();
        closure.GetProperty("start").GetString().ShouldBe($"{Start.AddDays(2):yyyy-MM-dd}");
        closure.GetProperty("channel").GetString().ShouldBe("vrbo");

        (await PostAsync("calendar/open", free)).ShouldBe(HttpStatusCode.NoContent);
        Count(await GetJsonAsync(path), "floor1").ShouldBe(1);
    }

    [Fact]
    public async Task Baza_ozu_rezervasiyani_ve_tarixceni_qoruyur()
    {
        var imported = CalendarBlock.CreateImported(
            UnitId.Floor2, new DateRange(Start, Start.AddDays(2)), Channel.Vrbo, "qorunan", DateTimeOffset.UtcNow);
        await using (var owner = AdminDatabase.CreateContext())
        {
            owner.Blocks.Add(imported);
            await owner.SaveChangesAsync();
        }

        await using var panel = AdminDatabase.CreateContext(AdminDatabase.ConnectionString);

        (await panel.Blocks.CountAsync(block => block.Id == imported.Id)).ShouldBe(1);
        (await panel.Blocks.Where(block => block.Id == imported.Id).ExecuteDeleteAsync()).ShouldBe(0);

        panel.Blocks.Add(CalendarBlock.CreateImported(
            UnitId.Floor2, new DateRange(Start, Start.AddDays(2)), Channel.Vrbo, "saxta", DateTimeOffset.UtcNow));
        (await Should.ThrowAsync<DbUpdateException>(() => panel.SaveChangesAsync()))
            .InnerException.ShouldBeOfType<PostgresException>().SqlState.ShouldBe(PostgresErrorCodes.InsufficientPrivilege);

        (await Should.ThrowAsync<PostgresException>(() => panel.AuditLog.ExecuteDeleteAsync()))
            .SqlState.ShouldBe(PostgresErrorCodes.InsufficientPrivilege);
    }

    [Fact]
    public async Task Rezervasiyalar_yalniz_girisden_sonra_gorunur_ve_panelden_deyismir()
    {
        var now = DateTimeOffset.UtcNow;
        await using (var owner = AdminDatabase.CreateContext())
        {
            var confirmed = Booking.Request(UnitId.Floor2, new DateRange(Start, Start.AddDays(2)), 5, "Aysel", "050 123 45 67", 260, now);
            confirmed.Confirm(now);
            owner.Bookings.AddRange(confirmed, Booking.Request(UnitId.Floor1, new DateRange(Start, Start.AddDays(2)), 2, "Beh göndərməyib", "050 123 45 68", 240, now));
            await owner.SaveChangesAsync();
        }

        using (var response = await _client.GetAsync(Api("bookings")))
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        await SignInAsync();
        var overview = await GetJsonAsync("bookings");

        var booking = overview.GetProperty("coming").EnumerateArray().ShouldHaveSingleItem();
        (booking.GetProperty("name").GetString(), booking.GetProperty("phone").GetString(), booking.GetProperty("unit").GetString())
            .ShouldBe(("Aysel", "+994501234567", "floor2"));
        (booking.GetProperty("total").GetInt32(), booking.GetProperty("paid").GetInt32(), booking.GetProperty("remaining").GetInt32()).ShouldBe((260, 50, 210));
        overview.GetProperty("past").GetArrayLength().ShouldBe(0);
        var today = overview.GetProperty("income").GetProperty("today");
        (today.GetProperty("total").GetInt32(), today.GetProperty("count").GetInt32()).ShouldBe((260, 1));

        await using var panel = AdminDatabase.CreateContext(AdminDatabase.ConnectionString);
        foreach (var forbidden in new Func<Task>[]
        {
            () => panel.Bookings.ExecuteDeleteAsync(),
            () => panel.Database.ExecuteSqlRawAsync("update bookings set confirmed_at = now()"),
        })
        {
            (await Should.ThrowAsync<PostgresException>(forbidden)).SqlState.ShouldBe(PostgresErrorCodes.InsufficientPrivilege);
        }
    }

    [Fact]
    public async Task Bot_yalniz_lazim_olani_oxuyur_hec_ne_yaza_bilmir()
    {
        await using var services = new ServiceCollection()
            .AddInfrastructure(AdminDatabase.BotConnectionString)
            .AddAlerts()
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var source = scope.ServiceProvider.GetRequiredService<IAlertSource>();

        (await source.GetFeedsAsync(CancellationToken.None)).Count.ShouldBe(6);
        await source.GetEventsAsync(["admin.signed_in"], DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow, CancellationToken.None);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await scope.ServiceProvider.GetRequiredService<IVisitReader>()
            .GetJourneysAsync(new DateRange(today.AddDays(-1), today.AddDays(1)), 5, CancellationToken.None);
        var chats = scope.ServiceProvider.GetRequiredService<IChatTotals>();
        (await chats.CountAsync(DateTimeOffset.UtcNow.AddDays(1), CancellationToken.None)).ShouldBe(0);
        await chats.GetCostAsync(CancellationToken.None);

        await using var bot = AdminDatabase.CreateContext(AdminDatabase.BotConnectionString);
        foreach (var forbidden in new Func<Task>[]
        {
            () => bot.Listings.Select(listing => listing.ExportTokenHash).ToListAsync(),
            () => bot.AdminAccounts.ToListAsync(),
            () => bot.Blocks.ToListAsync(),
            () => bot.Visits.Select(visit => visit.Address).ToListAsync(),
            () => bot.Conversations.Select(conversation => conversation.Address).ToListAsync(),
            () => bot.Set<ChatMessage>().Select(message => message.Text).ToListAsync(),
            () => bot.AuditLog.ExecuteDeleteAsync(),
            () => bot.Database.ExecuteSqlRawAsync(
                "insert into audit_log (id, action, actor, details, occurred_at) values (gen_random_uuid(), 'admin.signed_in', 'telegram', 'IP 10.0.0.1', now())"),
        })
        {
            (await Should.ThrowAsync<PostgresException>(forbidden)).SqlState.ShouldBe(PostgresErrorCodes.InsufficientPrivilege);
        }
    }

    [Fact]
    public async Task Sahibkar_bloku_botdan_gorur_ve_acir()
    {
        await SetUpAsync();
        for (var i = 0; i < 3; i++)
        {
            await PostAsync("session", new { password = "sehv", code = "000000" });
        }

        (await PostAsync("session", new { password = "sehv", code = "000000" })).ShouldBe(HttpStatusCode.NotFound);
        var address = _client.DefaultRequestHeaders.GetValues("X-Forwarded-For").Single();
        var command = $"/unblock_{address.Replace('.', '_')}";

        var messenger = new BotTests.Messenger();
        messenger.Receive(7, command);
        messenger.Receive(BotTests.Owner, "/blocked");
        messenger.Receive(BotTests.Owner, "/unblock_1_2");
        messenger.Receive(BotTests.Owner, command);
        messenger.Receive(BotTests.Owner, command);
        await BotTests.RunAsync(messenger, TimeSpan.FromHours(1), services => services
            .AddInfrastructure(AdminDatabase.BotConnectionString)
            .AddAlerts()
            .AddSingleton(TimeProvider.System)
            .AddScoped<AddressGuard>());

        messenger.Sent.Count.ShouldBe(4);
        messenger.Sent[0].Text.ShouldContain($"{address} — ");
        messenger.Buttons.ShouldHaveSingleItem().ShouldHaveSingleItem().ShouldBe(new ActionButton($"Aç: {address}", command));
        messenger.Sent[1].Text.ShouldContain("oxunmadı");
        messenger.Sent[2].Text.ShouldContain("blokdan çıxdı");
        messenger.Sent[3].Text.ShouldContain("bloklu deyil");
        (await PostAsync("session", new { password = "sehv", code = "000000" })).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Sohbet_yazilir_panelde_gorunur_ve_qaydalar_deyisir()
    {
        await using var factory = new ApiFactory { ConnectionString = AdminDatabase.OwnerConnectionString };
        await using var host = ChatEndpointTests.CreateHost(factory);
        using var guest = host.CreateClient();
        guest.DefaultRequestHeaders.Add("CF-Connecting-IP", "203.0.113.77");

        async Task<JsonElement> AskAsync(object body)
        {
            using var response = await guest.PostAsJsonAsync(new Uri("/v1/chat", UriKind.Relative), body);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        var id = (await AskAsync(new { text = "Salam" })).GetProperty("id").GetGuid();
        var second = await AskAsync(new { id, text = "Yer var?" });
        second.GetProperty("id").GetGuid().ShouldBe(id);
        second.GetProperty("text").GetString().ShouldBe("3. cavab");

        await SignInAsync();
        var assistant = await GetJsonAsync("assistant");
        var chat = assistant.GetProperty("conversations").EnumerateArray().Single(c => c.GetProperty("id").GetGuid() == id);
        chat.GetProperty("messages").EnumerateArray().Select(m => m.GetProperty("text").GetString())
            .ShouldBe(["Salam", "1. cavab", "Yer var?", "3. cavab"]);
        assistant.GetRawText().ShouldNotContain("203.0.113.77");
        assistant.GetProperty("cost").GetDecimal().ShouldBeGreaterThanOrEqualTo(0.02m);

        var version = assistant.GetProperty("notes").GetProperty("version").GetInt32();
        using var saved = await _client.PutAsJsonAsync(Api("assistant/notes"), new { version, text = "Giriş 14:00" });
        saved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var stale = await _client.PutAsJsonAsync(Api("assistant/notes"), new { version, text = "köhnə" });
        stale.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await GetJsonAsync("assistant")).GetProperty("notes").GetProperty("text").GetString().ShouldBe("Giriş 14:00");

        // Panel söhbəti nə silə, nə dəyişə bilər.
        await using var panel = AdminDatabase.CreateContext(AdminDatabase.ConnectionString);
        await Should.ThrowAsync<PostgresException>(() => panel.Conversations.ExecuteDeleteAsync());

        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IChatStore>().DeleteStartedBeforeAsync(DateTimeOffset.UtcNow.AddMinutes(1), CancellationToken.None);
        (await GetJsonAsync("assistant")).GetProperty("conversations").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Sayta_giris_sayilir_ve_statistikada_gorunur()
    {
        await using var host = new ApiFactory { ConnectionString = AdminDatabase.OwnerConnectionString };
        using var browser = host.CreateClient();

        async Task VisitAsync(Guid id, int seconds, string address, string country, string[] actions, string agent = "Mozilla/5.0 Chrome/140", string[]? steps = null)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/v1/visits", UriKind.Relative));
            request.Content = JsonContent.Create(new { id, seconds, actions, steps });
            request.Headers.Add("CF-Connecting-IP", address);
            request.Headers.Add("CF-IPCountry", country);
            request.Headers.TryAddWithoutValidation("User-Agent", agent);
            using var response = await browser.SendAsync(request);
            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        var first = Guid.NewGuid();
        await VisitAsync(first, 0, "203.0.113.5", "AZ", []);
        await VisitAsync(first, 60, "203.0.113.5", "AZ", ["whatsapp"], steps: ["0 hero", "10 floors", "25 photos:floor2", "40 location", "55 whatsapp"]);
        await VisitAsync(Guid.NewGuid(), 0, "203.0.113.5", "AZ", []);
        await VisitAsync(Guid.NewGuid(), 30, "203.0.113.6", "TR", ["whatsapp", "phone"]);
        await VisitAsync(Guid.NewGuid(), 30, "203.0.113.7", "US", [], "Googlebot/2.1");

        // Eyni anda gələn iki sorğu bir giriş olaraq qalır.
        var parallel = Guid.NewGuid();
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => VisitAsync(parallel, 30, "203.0.113.6", "TR", [])));

        await SignInAsync();
        var stats = await GetJsonAsync("stats?days=7");

        stats.GetProperty("totals").GetRawText().ShouldBe("""{"people":2,"visits":4,"averageSeconds":30}""");
        stats.GetProperty("previous").ValueKind.ShouldBe(JsonValueKind.Null);
        stats.GetProperty("countries").GetArrayLength().ShouldBe(2);
        JsonSerializer.Serialize(stats.GetProperty("actions"), Readable).ShouldBe("""[{"name":"WhatsApp","count":2},{"name":"Zəng","count":1}]""");
        stats.GetProperty("days").GetArrayLength().ShouldBe(1);

        // Hər giriş ayrıca: nə qədər qalıb, hansı bölmədə neçə saniyə, nəyə basıb.
        (await GetJsonAsync("stats/visits?days=7")).GetArrayLength().ShouldBe(4);
        (await GetJsonAsync("stats/visits?days=7&country=TR")).GetArrayLength().ShouldBe(2);
        (await GetJsonAsync("stats/visits?days=7&country=")).GetArrayLength().ShouldBe(0);
        var visit = (await GetJsonAsync("stats/visits?days=7&country=AZ")).EnumerateArray().Single(v => v.GetProperty("id").GetGuid() == first);
        visit.GetProperty("address").GetString().ShouldBe("203.0.113.5");
        JsonSerializer.Serialize(visit.GetProperty("steps"), Readable).ShouldBe(
            """[{"name":"Ana səhifə","floor":null,"seconds":10,"isAction":false},{"name":"Evimiz bölməsi","floor":null,"seconds":15,"isAction":false},"""
            + """{"name":"Mərtəbənin şəkillərinə baxmaq","floor":"floor2","seconds":15,"isAction":true},"""
            + """{"name":"Yer və yol bölməsi","floor":null,"seconds":15,"isAction":false},{"name":"WhatsApp","floor":null,"seconds":5,"isAction":true}]""");
        using var wrong = await _client.GetAsync(Api("stats?days=8"));
        wrong.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        // Bot məhdud icazə ilə eyni rəqəmləri oxuya bilir, ünvan mesaja düşmür.
        await using (var bot = new ServiceCollection()
            .AddInfrastructure(AdminDatabase.BotConnectionString)
            .AddAlerts()
            .AddScoped<GetVisitStats>()
            .AddScoped<VisitReports>()
            .BuildServiceProvider())
        {
            await using var botScope = bot.CreateAsyncScope();
            var reports = botScope.ServiceProvider.GetRequiredService<VisitReports>();
            var text = await reports.DescribeNowAsync() + await reports.DescribeLatestAsync();
            text.ShouldContain("Bu gün: 2 nəfər");
            text.ShouldContain("• Mərtəbənin şəkillərinə baxmaq, 2-ci mərtəbə: 15 san");
            text.ShouldNotContain("203.0.113");
        }

        // 30 gündən sonra ünvan silinir, say qalır.
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IVisitStore>()
            .ForgetAddressesAsync(DateTimeOffset.UtcNow.AddMinutes(1), CancellationToken.None);
        (await GetJsonAsync("stats/visits?days=7")).EnumerateArray().ShouldAllBe(v => v.GetProperty("address").ValueKind == JsonValueKind.Null);
        var later = await GetJsonAsync("stats?days=7");
        later.GetProperty("totals").GetProperty("people").GetInt32().ShouldBe(2);
    }

    /// <summary>Bir səhifə iki sorğunu eyni anda göndərə bilir. 27.12.2026-da bu, sahibkara xəta mesajı kimi getmişdi.</summary>
    [Fact]
    public async Task Eyni_anda_gelen_sorgular_xeta_mesaji_yaratmir()
    {
        var errors = Directory.CreateTempSubdirectory("qg-errors-").FullName;
        try
        {
            await using var host = new ApiFactory { ConnectionString = AdminDatabase.OwnerConnectionString, ErrorsPath = errors };
            using var browser = host.CreateClient();
            var ids = Enumerable.Range(0, 10).Select(_ => Guid.NewGuid()).ToList();

            async Task SendAsync(Guid id, int seconds)
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/v1/visits", UriKind.Relative));
                request.Content = JsonContent.Create(new { id, seconds });
                request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 Chrome/140");
                using var response = await browser.SendAsync(request);
                response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }

            await Task.WhenAll(ids.SelectMany(id => Enumerable.Range(1, 5).Select(seconds => SendAsync(id, seconds))));

            await using var context = AdminDatabase.CreateContext();
            (await context.Visits.CountAsync(visit => ids.Contains(visit.Id))).ShouldBe(ids.Count);
            Directory.GetFiles(errors).ShouldBeEmpty();

            await context.Visits.Where(visit => ids.Contains(visit.Id)).ExecuteDeleteAsync();
        }
        finally
        {
            Directory.Delete(errors, recursive: true);
        }
    }

    [Fact]
    public async Task Sahibkarin_oz_girisleri_sayilmir()
    {
        await using var host = new ApiFactory { ConnectionString = AdminDatabase.OwnerConnectionString };
        using var browser = host.CreateClient();
        var owner = _client.DefaultRequestHeaders.GetValues("X-Forwarded-For").Single();

        async Task<Guid> VisitAsync(string address)
        {
            var id = Guid.NewGuid();
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/v1/visits", UriKind.Relative));
            request.Content = JsonContent.Create(new { id, seconds = 10, actions = Array.Empty<string>() });
            request.Headers.Add("CF-Connecting-IP", address);
            request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 Chrome/140");
            using var response = await browser.SendAsync(request);
            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            return id;
        }

        async Task<bool> IsOwnerAsync(Guid id)
        {
            await using var context = AdminDatabase.CreateContext();
            return await context.Visits.Where(visit => visit.Id == id).Select(visit => visit.IsOwner).SingleAsync();
        }

        var old = await VisitAsync(owner);
        await using (var context = AdminDatabase.CreateContext())
        {
            await context.Visits.Where(visit => visit.Id == old)
                .ExecuteUpdateAsync(set => set.SetProperty(visit => visit.StartedAt, DateTimeOffset.UtcNow.AddDays(-8)));
        }

        var before = await VisitAsync(owner);
        var guest = await VisitAsync("203.0.113.90");

        // Giriş səhifəsini açmaq kifayət deyil, panelə daxil olmaq lazımdır.
        using (var refused = await _client.GetAsync(Api("stats?days=7")))
        {
            refused.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        (await IsOwnerAsync(before)).ShouldBeFalse();

        await SignInAsync();
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => GetJsonAsync("texts")));
        var after = await VisitAsync(owner);

        (await IsOwnerAsync(before)).ShouldBeTrue();
        (await IsOwnerAsync(after)).ShouldBeTrue();
        (await IsOwnerAsync(guest)).ShouldBeFalse();
        (await IsOwnerAsync(old)).ShouldBeFalse();

        var listed = (await GetJsonAsync("stats/visits?days=7")).EnumerateArray().Select(visit => visit.GetProperty("id").GetGuid()).ToList();
        listed.ShouldContain(guest);
        listed.ShouldNotContain(before);
        listed.ShouldNotContain(after);
        (await GetJsonAsync("stats?days=7")).GetProperty("ownerVisits").GetInt32().ShouldBe(2);

        // Ünvan başqasına keçəndən sonra yeni girişlər yenə sayılır.
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IVisitStore>()
            .ForgetOwnerAddressesAsync(DateTimeOffset.UtcNow.AddMinutes(1), CancellationToken.None);
        (await IsOwnerAsync(await VisitAsync(owner))).ShouldBeFalse();
        (await IsOwnerAsync(before)).ShouldBeTrue();

        // Panel girişin başqa heç nəyini dəyişə bilmir.
        await using var panel = AdminDatabase.CreateContext(AdminDatabase.ConnectionString);
        await Should.ThrowAsync<PostgresException>(
            () => panel.Visits.ExecuteUpdateAsync(set => set.SetProperty(visit => visit.Seconds, 0)));

        await using var cleanup = AdminDatabase.CreateContext();
        await cleanup.Visits.ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Ayrilmis_yer_dolanda_yukleme_dayanir()
    {
        await using var full = _factory.WithWebHostBuilder(host => host.UseSetting("Media:MaxTotalBytes", "64"));
        var storage = full.Services.GetRequiredService<IMediaStorage>();

        await storage.SaveAsync("a.jpg", new MemoryStream(Jpeg), 1000, CancellationToken.None);

        await Should.ThrowAsync<DomainException>(
            () => storage.SaveAsync("b.jpg", new MemoryStream(Jpeg), 1000, CancellationToken.None));
    }

    /// <summary>Saat irəli çəkilə bilir, bir dəqiqəlik gözləmə isə saniyənin bir hissəsidir.</summary>
    private sealed class FastClock : TimeProvider
    {
        public TimeSpan Offset { get; set; }

        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
            base.CreateTimer(callback, state, dueTime == ChangeHold.Delay ? TimeSpan.FromMilliseconds(500) : dueTime, period);
    }

    [Fact]
    public async Task Acma_gozleyir_ve_geri_alina_bilir()
    {
        var clock = new FastClock();
        await using var fast = _factory.WithWebHostBuilder(host =>
            host.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock)));
        _client.Dispose();
        await _factory.DisposeAsync();
        _factory = fast;
        _client = CreateClient();
        await SignInAsync();

        var dates = new { unit = "floor2", start = Start.AddDays(100), end = Start.AddDays(102) };
        async Task<int> CountAsync()
        {
            await using var context = AdminDatabase.CreateContext();
            return await context.Blocks.CountAsync(block => block.Range.Start == dates.start);
        }

        (await PostAsync("calendar/close", dates)).ShouldBe(HttpStatusCode.NoContent);
        clock.Offset = TimeSpan.FromMinutes(2);

        (await PostAsync("calendar/open", dates)).ShouldBe(HttpStatusCode.Accepted);
        (await PostAsync("calendar/undo", dates)).ShouldBe(HttpStatusCode.NoContent);
        await Task.Delay(1000);
        (await CountAsync()).ShouldBe(1);
        (await PostAsync("calendar/undo", dates)).ShouldBe(HttpStatusCode.Conflict);

        (await PostAsync("calendar/open", dates)).ShouldBe(HttpStatusCode.Accepted);
        (await CountAsync()).ShouldBe(1);
        for (var i = 0; i < 50 && await CountAsync() > 0; i++)
        {
            await Task.Delay(100);
        }

        (await CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Sayt_deyisikliyi_bir_deqiqe_sonra_gorur_geri_alinani_hec_vaxt()
    {
        await SignInAsync();
        await using var scope = _factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ISiteContentStore>();
        async Task<Guid[]> PublishedAsync(TimeSpan later) =>
            [.. (await store.GetPublishedAsync(DateTimeOffset.UtcNow + later, CancellationToken.None))
                .Single(s => s.Key == SectionKey.Hero).Media.Select(m => m.Id)];
        async Task SaveAsync(IEnumerable<Guid> ids)
        {
            var version = (await SectionAsync("hero")).GetProperty("version").GetInt32();
            using var saved = await _client.PutAsJsonAsync(Api("content/hero"), new { version, mediaIds = ids });
            saved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        var before = await PublishedAsync(TimeSpan.Zero);
        var changed = before.Reverse().ToArray();

        await SaveAsync(changed);
        (await PublishedAsync(TimeSpan.Zero)).ShouldBe(before);
        (await PublishedAsync(TimeSpan.FromSeconds(61))).ShouldBe(changed);

        await SaveAsync(before);
        (await PublishedAsync(TimeSpan.Zero)).ShouldBe(before);
        (await PublishedAsync(TimeSpan.FromSeconds(59))).ShouldBe(before);
        (await PublishedAsync(TimeSpan.FromSeconds(61))).ShouldBe(before);
    }

    [Fact]
    public async Task Metn_deyisir_sayta_bir_deqiqe_sonra_cixir_ve_evvelki_hal_qalir()
    {
        await SignInAsync();
        await using var scope = _factory.Services.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<ISiteTextReader>();
        const string key = "az.hero.title";

        async Task<HttpStatusCode> SaveAsync(int version, object values)
        {
            using var saved = await _client.PutAsJsonAsync(Api("texts/hero"), new { version, values });
            return saved.StatusCode;
        }

        async Task<JsonElement> HeroAsync() =>
            (await GetJsonAsync("texts")).EnumerateArray().Single(t => t.GetProperty("group").GetString() == "hero");

        var version = (await HeroAsync()).GetProperty("version").GetInt32();
        var title = new Dictionary<string, string> { [key] = "Yeni başlıq <b>" };

        (await SaveAsync(version, title)).ShouldBe(HttpStatusCode.NoContent);
        (await SaveAsync(version, title)).ShouldBe(HttpStatusCode.Conflict);
        (await SaveAsync(version + 1, new Dictionary<string, string> { ["az.footer.rights"] = "x" })).ShouldBe(HttpStatusCode.BadRequest);
        (await SaveAsync(version + 1, new Dictionary<string, string?> { [key] = null })).ShouldBe(HttpStatusCode.BadRequest);

        (await HeroAsync()).GetProperty("values").GetProperty(key).GetString().ShouldBe(title[key]);
        (await reader.GetPublishedAsync(DateTimeOffset.UtcNow, CancellationToken.None)).ShouldNotContainKey(key);
        (await reader.GetPublishedAsync(DateTimeOffset.UtcNow.AddSeconds(61), CancellationToken.None))[key].ShouldBe(title[key]);

        (await SaveAsync(version + 1, new Dictionary<string, string>())).ShouldBe(HttpStatusCode.NoContent);
        (await reader.GetPublishedAsync(DateTimeOffset.UtcNow.AddSeconds(61), CancellationToken.None)).ShouldNotContainKey(key);
        (await GetJsonAsync("texts/hero/previous"))[0].GetProperty("values").GetProperty(key).GetString().ShouldBe(title[key]);
        (await GetJsonAsync("history")).EnumerateArray()
            .Count(e => e.GetProperty("action").GetString() == "texts.updated" && e.GetProperty("details").GetString() == "Hero: 1 mətn")
            .ShouldBe(2);
    }

    [Fact]
    public async Task Sehv_sorgu_400_alir_500_yox()
    {
        await SignInAsync();

        (await PostAsync("calendar/close", new { unit = "yoxdur" })).ShouldBe(HttpStatusCode.BadRequest);
        using var response = await _client.GetAsync(Api("content/yoxdur/previous"));
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Gizli_linki_acmayana_panel_gorunmur()
    {
        const string key = "yalniz-test-ucun-gizli-unvan-acari-01";
        await using var guarded = _factory.WithWebHostBuilder(host => host.UseSetting("Admin:EntryKey", key));
        using var client = guarded.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
        });

        async Task<HttpResponseMessage> Get(string path) => await client.GetAsync(new Uri(path, UriKind.Relative));

        foreach (var path in new[] { "/", "/setup", "/api/v1/session", "/e/", "/e/sehv", $"/e/{key}1" })
        {
            using var hidden = await Get(path);
            hidden.StatusCode.ShouldBe(HttpStatusCode.NotFound, path);
            var page = await hidden.Content.ReadAsStringAsync();
            page.ShouldContain("<h1>404 Not Found</h1>");
            page.ShouldNotContain("Quba");
        }

        using var entry = await Get($"/e/{key}/setup");
        entry.Headers.Location!.OriginalString.ShouldBe("/setup");
        using var elsewhere = await Get($"/e/{key}//basqa.az");
        elsewhere.Headers.Location!.OriginalString.ShouldBe("/");

        // Link giriş deyil: şifrə və kod yenə tələb olunur.
        using var session = await Get("/api/v1/session");
        session.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Qoruyucu_basliqlar_var()
    {
        using var response = await _client.GetAsync(Api("session"));

        response.Headers.GetValues("Content-Security-Policy").Single().ShouldContain("default-src 'self'");
        response.Headers.GetValues("X-Frame-Options").ShouldBe(["DENY"]);
        response.Headers.Contains("Server").ShouldBeFalse();
    }
}
