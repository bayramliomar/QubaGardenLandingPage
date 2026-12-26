using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Shouldly;
using Xunit;

namespace QubaGarden.Integration.Tests;

/// <summary>
/// API-nin real şəkildə qalxdığını yoxlayır. Verilənlər bazası tələb etmir —
/// <c>/health/live</c> qəsdən asılılıqlara toxunmur.
/// </summary>
public sealed class HealthEndpointTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public HealthEndpointTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Liveness_verilenler_bazasi_olmadan_da_cavab_verir()
    {
        // Vacibdir: DB düşəndə orkestrator konteyneri yenidən başlatmamalıdır.
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative))
            .ConfigureAwait(true);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Readiness_verilenler_bazasi_olmadan_saglam_deyil()
    {
        // DB yoxdursa trafik qəbul etməməliyik — əks halda sorğular xəta ilə qarşılanar.
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative))
            .ConfigureAwait(true);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Sayt_mezmunu_qurulmayibsa_teqvim_yene_isleyir()
    {
        // Canlı serverdə Media ayarı hələ yoxdur; API ona görə dayansa, Booking təqvimsiz qalar.
        await using var production = _factory.WithWebHostBuilder(host => host.UseEnvironment("Production"));
        using var client = production.CreateClient();

        using var live = await client.GetAsync(new Uri("/health/live", UriKind.Relative));
        using var site = await client.GetAsync(new Uri("/v1/site", UriKind.Relative));

        live.StatusCode.ShouldBe(HttpStatusCode.OK);
        site.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Namelum_marsrut_404_qaytarir()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/yoxdur", UriKind.Relative))
            .ConfigureAwait(true);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}

/// <summary>Testlər üçün API host-u. Əlçatmaz DB ünvanı verilir — qəsdən.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    // Host qəsdən əlçatmazdır: readiness-in həqiqətən DB-ni yoxladığını sübut edir.
    internal string ConnectionString { get; init; } =
        "Host=127.0.0.1;Port=1;Database=test;Username=test;Password=test;Timeout=1;Command Timeout=1";

    /// <summary>Botun oxuduğu xətalar bura yazılır.</summary>
    internal string? ErrorsPath { get; init; }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureHostConfiguration(config =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Postgres"] = ConnectionString,
                ["Errors:Path"] = ErrorsPath,
            }));

        return base.CreateHost(builder);
    }
}
