using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Content;
using Shouldly;

namespace QubaGarden.Integration.Tests;

/// <summary>Sayt və qonaq tətbiqi bu cavaba bağlıdır — sahələrin adı dəyişməməlidir.</summary>
public sealed class SiteContentEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private sealed class Reader : ISiteContentReader
    {
        public Task<IReadOnlyList<SectionContent>> GetPublishedAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SectionContent>>(
            [
                new SectionContent(SectionKey.Hero, 3,
                [
                    MediaAsset.Create(Guid.NewGuid(), MediaKind.Video, "https://misal.az/a.mp4", 1, DateTimeOffset.UtcNow),
                    MediaAsset.Create(Guid.NewGuid(), MediaKind.Image, "b.jpg", 1, DateTimeOffset.UtcNow),
                ]),
            ]);
    }

    [Fact]
    public async Task Yalniz_nov_ve_unvan_verilir()
    {
        await using var host = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddScoped<ISiteContentReader, Reader>()));
        using var client = host.CreateClient();

        var hero = (await client.GetFromJsonAsync<JsonElement>(new Uri("/v1/site", UriKind.Relative))).GetProperty("hero");

        hero.GetRawText().ShouldBe(
            """[{"kind":"video","url":"https://misal.az/a.mp4"},{"kind":"image","url":"http://localhost:5127/media/b.jpg"}]""");
    }
}
