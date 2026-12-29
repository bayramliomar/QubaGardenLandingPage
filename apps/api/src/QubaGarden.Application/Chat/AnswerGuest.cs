using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Application.Bookings;
using QubaGarden.Domain.Chat;

namespace QubaGarden.Application.Chat;

/// <param name="MaxCost">Son 30 günün xərc həddi, dollarla.</param>
public sealed record ChatLimits(decimal MaxCost)
{
    /// <summary>Bir internet ünvanından gündə.</summary>
    public const int PerVisitor = 30;

    /// <summary>Ünvanı saxtalaşdırmaq olar, ona görə ümumi hədd də var.</summary>
    public const int PerDay = 500;
}

public enum ChatOutcome
{
    Answered,
    /// <summary>Qonağın və ya günün mesaj həddi dolub.</summary>
    LimitReached,
    /// <summary>Son 30 günün xərc həddi dolub.</summary>
    BudgetSpent,
    /// <summary>Cavab <see cref="AnswerGuard"/>-dan keçmədi.</summary>
    Blocked,
    /// <summary>Model cavab vermədi və ya imtina etdi.</summary>
    Unavailable,
}

/// <param name="Stay">Söhbətdə son yoxlanan günlər — sayt onu modelin sözündən asılı olmadan göstərir.</param>
public sealed record ChatAnswer(ChatOutcome Outcome, Guid? ConversationId = null, string? Text = null, Stay? Stay = null);

/// <summary>Qonağın sualına cavab verir. Təqvimi dəyişmir, rezervasiya etmir; qiyməti kod deyir, model yox.</summary>
public sealed class AnswerGuest(
    IChatStore store, IAssistant assistant, CheckStay checkStay, ISiteTextReader texts, ChatLimits limits, TimeProvider timeProvider,
    ChatBooking? booking = null)
{
    public async Task<ChatAnswer> ExecuteAsync(
        Guid? conversationId, string question, string? address, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();

        if (await store.GetCostAsync(cancellationToken).ConfigureAwait(false) >= limits.MaxCost)
        {
            return new ChatAnswer(ChatOutcome.BudgetSpent);
        }

        if (await IsLimitReachedAsync(address, now, cancellationToken).ConfigureAwait(false))
        {
            return new ChatAnswer(ChatOutcome.LimitReached);
        }

        // Vaxtı bitib silinmiş söhbət yenidən başlayır.
        var conversation = conversationId is { } id
            ? await store.FindAsync(id, cancellationToken).ConfigureAwait(false)
            : null;
        if (conversation is null)
        {
            conversation = Conversation.Start(address, now);
            store.Add(conversation);
        }

        if (conversation.Messages.Count(message => message.IsGuest) >= Conversation.MaxGuestMessages)
        {
            return new ChatAnswer(ChatOutcome.LimitReached);
        }

        conversation.Ask(question, now);
        // Modeldən əvvəl yazılır: eyni anda gələn sorğular da həddə düşsün.
        await store.SaveAsync(cancellationToken).ConfigureAwait(false);

        var notes = await store.GetNotesAsync(cancellationToken).ConfigureAwait(false);
        var changes = await texts.GetPublishedAsync(now, cancellationToken).ConfigureAwait(false);
        Stay? stay = null;

        var rules = AssistantRules.Write(BakuTime.DayOf(now), notes.Text, changes, booking is not null);
        if (booking is not null)
        {
            rules += await booking.DescribeDiscountsAsync(conversation.Id, cancellationToken).ConfigureAwait(false);
        }

        // Əvvəlki cavablar yoxlamadan keçib: oradakı qiymət təkrar deyilə bilər.
        List<string> amounts = [.. conversation.Messages.Where(message => !message.IsGuest).Select(message => message.Text)];
        AssistantReply reply;
        try
        {
            reply = await assistant.ReplyAsync(
                new AssistantRequest(rules, conversation.Messages, booking is null ? null : AskDiscountAsync),
                async dates =>
                {
                    var answer = await checkStay.ExecuteAsync(dates, cancellationToken).ConfigureAwait(false);
                    if (answer.Stay is { } found && booking is not null)
                    {
                        answer = answer with { Stay = await booking.PriceAsync(found, conversation.Id, cancellationToken).ConfigureAwait(false) };
                        amounts.AddRange(answer.Stay!.Units.Select(unit => unit.Price).OfType<StayPrice>()
                            .SelectMany(price => price.Nights.Append(price.Total)).Select(amount => $"{amount} AZN"));
                    }

                    stay = answer.Stay ?? stay;
                    return answer;
                },
                cancellationToken).ConfigureAwait(false);
        }
        catch (AssistantException error)
        {
            conversation.AddCost(error.Cost);
            await store.SaveAsync(cancellationToken).ConfigureAwait(false);
            throw;
        }

        conversation.AddCost(reply.Cost);
        // Saxlanan cavab söhbətə də yazılmır: model onu sonra təkrar edərdi.
        var isSafe = reply.Text is not null && AnswerGuard.IsSafe(reply.Text, rules, string.Join('\n', amounts));
        if (isSafe)
        {
            conversation.Answer(reply.Text!, timeProvider.GetUtcNow());
        }

        await store.SaveAsync(cancellationToken).ConfigureAwait(false);

        return reply.Text is null ? new ChatAnswer(ChatOutcome.Unavailable, conversation.Id)
            : isSafe ? new ChatAnswer(ChatOutcome.Answered, conversation.Id, reply.Text, stay)
            : new ChatAnswer(ChatOutcome.Blocked, conversation.Id, Stay: stay);

        async Task<string> AskDiscountAsync(DiscountWish wish)
        {
            amounts.Add($"{wish.Total} AZN");
            return await booking!.AskAsync(conversation.Id, stay, wish, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<bool> IsLimitReachedAsync(string? address, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var dayAgo = now - TimeSpan.FromDays(1);

        return await store.CountQuestionsAsync(address: null, dayAgo, cancellationToken).ConfigureAwait(false) >= ChatLimits.PerDay
            || (address is not null
                && await store.CountQuestionsAsync(address, dayAgo, cancellationToken).ConfigureAwait(false) >= ChatLimits.PerVisitor);
    }
}

/// <summary>30 gündən köhnə söhbətləri silir.</summary>
public sealed class ForgetConversations(IChatStore store, TimeProvider timeProvider)
{
    public Task ExecuteAsync(CancellationToken cancellationToken = default) =>
        store.DeleteStartedBeforeAsync(timeProvider.GetUtcNow() - Conversation.Lifetime, cancellationToken);
}
