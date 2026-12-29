using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Chat;
using QubaGarden.Domain.Units;

namespace QubaGarden.Infrastructure.Chat;

/// <summary>Claude. Yalnız <c>api.anthropic.com</c>-a qoşulur; bazaya və təqvimə özü çıxa bilmir.</summary>
/// <remarks>Dövrə bizdədir: modelin alətlərini (<see cref="CheckStay"/> və endirimi sahibkardan soruşmaq) bizim kod işlədir.</remarks>
internal sealed class ClaudeAssistant : IAssistant, IDisposable
{
    public const string Address = "https://api.anthropic.com";

    private const string ToolName = "check_stay";
    private const string DiscountToolName = "ask_discount";

    /// <summary>Bir sualda ən çoxu bu qədər günlər yoxlaması; sonrakı cavab mətn olmalıdır.</summary>
    private const int MaxRounds = 5;

    private const int MaxTokens = 4000;

    /// <summary>Milyon token üçün dollar: giriş, keşə yazma, keşdən oxuma, çıxış.</summary>
    private static readonly Dictionary<string, Price> Prices = new(StringComparer.Ordinal)
    {
        ["claude-opus-5-6"] = new(4m, 5m, 0.20m, 20m),
        ["claude-sonnet-5-6"] = new(2m, 2.5m, 0.10m, 10m),
        ["claude-haiku-5-5"] = new(0.10m, 0.125m, 0.01m, 0.50m),
    };

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly AnthropicClient _client;
    private readonly string _model;
    private readonly Price _price;

    public ClaudeAssistant(ChatOptions options, HttpClient http)
    {
        _model = options.Model;
        _price = Prices.GetValueOrDefault(options.Model)
            ?? throw new InvalidOperationException($"Chat:Model tanınmır. Olar: {string.Join(", ", Prices.Keys)}");
        _client = new AnthropicClient
        {
            ApiKey = options.ApiKey,
            // Mühit dəyişəni başqa ünvan göstərə bilməsin.
            BaseUrl = Address,
            HttpClient = http,
            MaxRetries = 1,
            Timeout = TimeSpan.FromSeconds(25),
        };
    }

    public async Task<AssistantReply> ReplyAsync(
        AssistantRequest request, Func<StayDates, Task<StayAnswer>> checkStay, CancellationToken cancellationToken)
    {
        List<BetaMessageParam> messages = [.. request.Messages.Select(BetaMessageParam (message) => message.IsGuest
            ? new BetaUserMessageParam { Content = message.Text }
            : new BetaAssistantMessageParam { Content = message.Text })];
        var cost = 0m;

        try
        {
            for (var round = 1; round <= MaxRounds; round++)
            {
                var reply = await _client.Beta.Messages.Create(Describe(request, messages, round), cancellationToken).ConfigureAwait(false);
                cost += _price.Of(reply.Usage);

                if (reply.StopReason != "tool_use")
                {
                    var text = string.Concat(reply.Content.Select(block => block.Value).OfType<BetaTextBlock>().Select(block => block.Text)).Trim();
                    return new AssistantReply(reply.StopReason == "end_turn" && text.Length > 0 ? text : null, cost);
                }

                messages.Add(new BetaAssistantMessageParam
                {
                    Content = reply.Content.Select(block => new BetaContentBlockParam(block.Json)).ToList(),
                });
                messages.Add(new BetaUserMessageParam
                {
                    Content = await AnswerToolsAsync(reply, checkStay, request.AskDiscount).ConfigureAwait(false),
                });
            }

            return new AssistantReply(Text: null, cost);
        }
        catch (Exception error) when (
            error is AnthropicException or HttpRequestException or JsonException
            || (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // Xidmətin öz mətni yazılmır: içində sorğunun bir hissəsi ola bilər.
            var status = error is AnthropicApiException api ? $"HTTP {(int)api.StatusCode}" : error.GetType().Name;
            throw new AssistantException($"Köməkçi cavab vermədi: {status}") { Cost = cost };
        }
    }

    public void Dispose() => _client.Dispose();

    private MessageCreateParams Describe(AssistantRequest request, List<BetaMessageParam> messages, int round) => new()
    {
        Model = _model,
        MaxTokens = MaxTokens,
        // Bir model cavab verməkdən imtina edəndə sorğunu Anthropic-in tövsiyə etdiyi başqa modeli cavablandırır.
        Betas = ["server-side-fallback-2026-07-01"],
        Fallbacks = new Default(),
        OutputConfig = new BetaOutputConfig { Effort = Effort.Low },
        System = new List<BetaTextBlockParam> { new() { Text = request.Rules, CacheControl = new BetaCacheControlEphemeral() } },
        CacheControl = new BetaCacheControlEphemeral(),
        Tools = request.AskDiscount is null ? [Tool] : [Tool, DiscountTool],
        ToolChoice = round == MaxRounds ? new BetaToolChoiceNone() : new BetaToolChoiceAuto(),
        Messages = [.. messages],
    };

    private static readonly BetaTool Tool = new()
    {
        Name = ToolName,
        Description = "Looks in the real calendar whether days are free, for the first floor, the second floor and the whole house at once. "
            + "Also gives the taken nights within two weeks around, so that near free days can be offered. "
            + "In 'occupied', 'start' is the first taken night and 'end' is the day it is free again.",
        InputSchema = new InputSchema
        {
            Properties = new Dictionary<string, JsonElement>
            {
                ["check_in"] = JsonSerializer.SerializeToElement(new { type = "string", description = "Arrival day, YYYY-MM-DD" }),
                ["check_out"] = JsonSerializer.SerializeToElement(new { type = "string", description = "Leaving day, YYYY-MM-DD" }),
            },
            Required = ["check_in", "check_out"],
        },
    };

    private static async Task<List<BetaContentBlockParam>> AnswerToolsAsync(
        BetaMessage reply, Func<StayDates, Task<StayAnswer>> checkStay, Func<DiscountWish, Task<string>>? askDiscount)
    {
        var results = new List<BetaContentBlockParam>();

        foreach (var call in reply.Content.Select(block => block.Value).OfType<BetaToolUseBlock>())
        {
            if (call.Name == DiscountToolName && askDiscount is not null)
            {
                results.Add(new BetaToolResultBlockParam
                {
                    ToolUseID = call.ID,
                    Content = ParseWish(call) is { } wish
                        ? await askDiscount(wish).ConfigureAwait(false)
                        : "The owner was not asked: 'part' must be floor1, floor2 or wholeHouse and 'total' a whole number.",
                });
                continue;
            }

            var answer = call.Name == ToolName
                ? await checkStay(new StayDates(Text(call, "check_in"), Text(call, "check_out"))).ConfigureAwait(false)
                : new StayAnswer(Stay: null, "There is no such tool.");

            results.Add(new BetaToolResultBlockParam
            {
                ToolUseID = call.ID,
                Content = JsonSerializer.Serialize(answer, Json),
                IsError = answer.Problem is not null,
            });
        }

        return results;
    }

    private static readonly BetaTool DiscountTool = new()
    {
        Name = DiscountToolName,
        Description = "Asks the owner whether a lower price is possible for the days checked last with check_stay. "
            + "The owner answers later by phone; this tool never agrees to a discount itself.",
        InputSchema = new InputSchema
        {
            Properties = new Dictionary<string, JsonElement>
            {
                ["part"] = JsonSerializer.SerializeToElement(new { type = "string", @enum = new[] { "floor1", "floor2", "wholeHouse" } }),
                ["total"] = JsonSerializer.SerializeToElement(new { type = "integer", description = "The total for all nights that the guest wants to pay, in AZN" }),
            },
            Required = ["part", "total"],
        },
    };

    private static DiscountWish? ParseWish(BetaToolUseBlock call)
    {
        UnitId? unit = Text(call, "part") switch
        {
            "floor1" => UnitId.Floor1,
            "floor2" => UnitId.Floor2,
            "wholeHouse" => UnitId.WholeHouse,
            _ => null,
        };

        return unit is { } part && call.Input.TryGetValue("total", out var value) && value.ValueKind == JsonValueKind.Number
            && value.TryGetInt32(out var total)
                ? new DiscountWish(part, total)
                : null;
    }

    private static string? Text(BetaToolUseBlock call, string name) =>
        call.Input.TryGetValue(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private sealed record Price(decimal Input, decimal CacheWrite, decimal CacheRead, decimal Output)
    {
        public decimal Of(BetaUsage usage) =>
            ((usage.InputTokens * Input)
                + ((usage.CacheCreationInputTokens ?? 0) * CacheWrite)
                + ((usage.CacheReadInputTokens ?? 0) * CacheRead)
                + (usage.OutputTokens * Output)) / 1_000_000m;
    }
}
