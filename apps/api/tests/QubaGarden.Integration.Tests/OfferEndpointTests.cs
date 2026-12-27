using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Partnership;
using QubaGarden.Infrastructure.Mail;
using Shouldly;

namespace QubaGarden.Integration.Tests;

/// <summary>Əməkdaşlıq təklifi real HTTP ilə, məktub göndərilmədən.</summary>
public sealed class OfferEndpointTests
{
    private const string Resort = "resort@example.com";

    private static readonly Uri Path = new("/v1/offer", UriKind.Relative);

    private static readonly object Body = new { topic = "rental", name = "Test", email = "test@example.org", text = "Salam" };

    private sealed class Mail(bool isDown) : IOfferMail
    {
        public Task SendAsync(Offer offer, CancellationToken cancellationToken) =>
            isDown ? throw new OfferMailException("Məktub getmədi: GeneralFailure") : Task.CompletedTask;
    }

    private static WebApplicationFactory<Program> CreateHost(ApiFactory factory, bool isDown = false) => factory.WithWebHostBuilder(host => host
        .UseSetting("Mail:Address", Resort)
        .UseSetting("Mail:Password", "yalniz-test-ucun")
        .ConfigureTestServices(services => services.AddSingleton<IOfferMail>(new Mail(isDown))));

    [Fact]
    public async Task Mail_qurulmayibsa_baglidir()
    {
        await using var host = new ApiFactory();
        using var client = host.CreateClient();

        (await client.GetStringAsync(Path)).ShouldBe("""{"enabled":false}""");
        using var response = await client.PostAsJsonAsync(Path, Body);
        response.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task Teklif_qebul_olunur_6_cisi_yox_ve_unvan_gorunmur()
    {
        await using var factory = new ApiFactory();
        await using var host = CreateHost(factory);
        using var client = host.CreateClient();

        (await client.GetStringAsync(Path)).ShouldBe("""{"enabled":true}""");
        using (var wrong = await client.PostAsJsonAsync(Path, new { topic = "rental", name = "Test", email = "yox", text = "Salam" }))
        {
            wrong.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await wrong.Content.ReadAsStringAsync()).ShouldNotContain(Resort);
        }

        for (var i = 0; i < OfferLimits.PerVisitor; i++)
        {
            using var sent = await client.PostAsJsonAsync(Path, Body);
            sent.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using var over = await client.PostAsJsonAsync(Path, Body);
        over.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Mail_islemirse_xeta_verilir_ve_unvan_gorunmur()
    {
        await using var factory = new ApiFactory();
        await using var host = CreateHost(factory, isDown: true);
        using var client = host.CreateClient();

        using var response = await client.PostAsJsonAsync(Path, Body);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await response.Content.ReadAsStringAsync()).ShouldNotContain(Resort);
    }

    [Fact]
    public void Mektub_resorta_gelir_cavab_gonderene_gedir()
    {
        using var message = GmailSender.Compose(Offer.TryCreate("rental", "Test", "test@example.org", "<b>Salam</b>")!, Resort);

        message.To.ShouldHaveSingleItem().Address.ShouldBe(Resort);
        message.From!.Address.ShouldBe(Resort);
        message.ReplyToList.ShouldHaveSingleItem().Address.ShouldBe("test@example.org");
        message.Subject.ShouldBe("Əməkdaşlıq təklifi: Kirayə evinizi inkişaf etdirək");
        message.IsBodyHtml.ShouldBeFalse();
        message.Body.ShouldContain("<b>Salam</b>");
    }
}
