using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Chat;
using QubaGarden.Domain.Chat;
using QubaGarden.Domain.Units;
using QubaGarden.Infrastructure.Chat;
using Shouldly;

namespace QubaGarden.Integration.Tests;

/// <summary>Claude ilə danışıq — real şəbəkəsiz.</summary>
public sealed class ClaudeAssistantTests
{
    private const string Key = "yalniz-test-ucun-acar";

    private const string Usage = """
        "usage":{"input_tokens":1000,"cache_creation_input_tokens":1000,"cache_read_input_tokens":10000,"output_tokens":100}
        """;

    private sealed class Service(params (HttpStatusCode Status, string Body)[] answers) : HttpMessageHandler
    {
        public List<JsonElement> Requests { get; } = [];

        public Uri? Address { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Address = request.RequestUri;
            Requests.Add(JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement);
            var (status, body) = answers[Math.Min(Requests.Count, answers.Length) - 1];
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private static string Message(string stopReason, string content) => $$"""
        {"id":"msg_1","type":"message","role":"assistant","model":"claude-opus-5-6","content":[{{content}}],"stop_reason":"{{stopReason}}","stop_sequence":null,{{Usage}}}
        """;

    private static async Task<(AssistantReply Reply, List<StayDates> Checked)> AskAsync(Service service)
    {
        using var http = new HttpClient(service);
        using var assistant = new ClaudeAssistant(new ChatOptions { ApiKey = Key }, http);
        var conversation = Conversation.Start(null, DateTimeOffset.UtcNow);
        conversation.Ask("Yer var?", DateTimeOffset.UtcNow);
        var dates = new List<StayDates>();

        var reply = await assistant.ReplyAsync(
            new AssistantRequest("Qaydalar", conversation.Messages),
            asked =>
            {
                dates.Add(asked);
                return Task.FromResult(new StayAnswer(
                    new Stay(new DateOnly(2027, 1, 15), new DateOnly(2027, 1, 17), [new StayUnit(UnitId.Floor1, true, [])]), null));
            },
            CancellationToken.None);
        return (reply, dates);
    }

    [Fact]
    public async Task Gunler_bizim_koddan_sorusulur_ve_xerc_sayilir()
    {
        using var service = new Service(
            (HttpStatusCode.OK, Message("tool_use", """
                {"type":"thinking","thinking":"","signature":"abc"},
                {"type":"tool_use","id":"toolu_1","name":"check_stay","input":{"check_in":"2027-01-15","check_out":"2027-01-17"}}
                """)),
            (HttpStatusCode.OK, Message("end_turn", """{"type":"text","text":"Bəli, boşdur."}""")));

        var (reply, dates) = await AskAsync(service);

        reply.Text.ShouldBe("Bəli, boşdur.");
        reply.Cost.ShouldBe(2 * 0.013m);
        dates.ShouldHaveSingleItem().ShouldBe(new StayDates("2027-01-15", "2027-01-17"));
        service.Address!.Host.ShouldBe("api.anthropic.com");

        var messages = service.Requests[1].GetProperty("messages");
        messages.GetArrayLength().ShouldBe(3);
        messages[1].GetProperty("content")[0].GetProperty("signature").GetString().ShouldBe("abc");
        var result = messages[2].GetProperty("content")[0];
        result.GetProperty("tool_use_id").GetString().ShouldBe("toolu_1");
        result.GetProperty("content").ToString().ShouldContain("\"unit\":\"floor1\",\"isFree\":true");
    }

    [Theory]
    [InlineData("refusal", """{"type":"text","text":"yarımçıq"}""")]
    [InlineData("max_tokens", """{"type":"text","text":"yarımçıq"}""")]
    [InlineData("end_turn", "")]
    public async Task Yarimciq_cavab_qonaga_verilmir(string stopReason, string content)
    {
        using var service = new Service((HttpStatusCode.OK, Message(stopReason, content)));

        (await AskAsync(service)).Reply.Text.ShouldBeNull();
    }

    [Fact]
    public async Task Sonsuz_yoxlama_dayandirilir()
    {
        using var service = new Service((HttpStatusCode.OK, Message(
            "tool_use", """{"type":"tool_use","id":"toolu_1","name":"check_stay","input":{}}""")));

        (await AskAsync(service)).Reply.Text.ShouldBeNull();

        service.Requests.Count.ShouldBe(5);
        service.Requests[^1].GetProperty("tool_choice").GetProperty("type").GetString().ShouldBe("none");
    }

    [Fact]
    public async Task Xetada_acar_ve_sual_gorunmur()
    {
        using var service = new Service((HttpStatusCode.Unauthorized, """{"type":"error","error":{"type":"authentication_error","message":"Yer var?"}}"""));

        var error = await Should.ThrowAsync<AssistantException>(() => AskAsync(service));

        error.Message.ShouldContain("401");
        error.ToString().ShouldNotContain(Key);
        error.ToString().ShouldNotContain("Yer var?");
    }
}

/// <summary>Söhbət real HTTP və real Postgres ilə, saxta modellə.</summary>
public sealed class ChatEndpointTests
{
    private static readonly Uri Path = new("/v1/chat", UriKind.Relative);

    internal sealed class Assistant : IAssistant
    {
        public async Task<AssistantReply> ReplyAsync(
            AssistantRequest request, Func<StayDates, Task<StayAnswer>> checkStay, CancellationToken cancellationToken)
        {
            await checkStay(new StayDates("2027-01-15", "2027-01-17"));
            return new AssistantReply($"{request.Messages.Count}. cavab", 0.01m);
        }
    }

    internal static WebApplicationFactory<Program> CreateHost(ApiFactory factory) => factory.WithWebHostBuilder(host => host
        .UseSetting("Chat:ApiKey", "yalniz-test-ucun-acar")
        .ConfigureTestServices(services => services.AddSingleton<IAssistant, Assistant>()));

    [Fact]
    public async Task Acar_yoxdursa_sohbet_baglidir()
    {
        await using var host = new ApiFactory { ConnectionString = AdminDatabase.OwnerConnectionString };
        using var client = host.CreateClient();

        (await client.GetStringAsync(Path)).ShouldBe("""{"enabled":false}""");
        using var response = await client.PostAsJsonAsync(Path, new { text = "Salam" });
        response.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
    }

    [Theory]
    [InlineData("  ")]
    [InlineData(null)]
    [InlineData("\u200B\u200B")]
    [InlineData("uzun")]
    public async Task Bos_ve_uzun_sual_qebul_edilmir(string? text)
    {
        await using var factory = new ApiFactory { ConnectionString = AdminDatabase.OwnerConnectionString };
        await using var host = CreateHost(factory);
        using var client = host.CreateClient();

        using var response = await client.PostAsJsonAsync(Path, new { text = text == "uzun" ? new string('a', 501) : text });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
