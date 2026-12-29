using QubaGarden.Application.Chat;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Chat;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Abstractions;

/// <summary>Söhbətlərin yazılması — yalnız açıq API.</summary>
public interface IChatStore
{
    Task<Conversation?> FindAsync(Guid id, CancellationToken cancellationToken);

    void Add(Conversation conversation);

    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>Qonaqların mesajları. <paramref name="address"/> verilməyibsə, hamısının.</summary>
    Task<int> CountQuestionsAsync(string? address, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>Qalan söhbətlərin cəmi xərci. Söhbət 30 gün qaldığı üçün bu, son 30 günün xərcidir.</summary>
    Task<decimal> GetCostAsync(CancellationToken cancellationToken);

    Task DeleteStartedBeforeAsync(DateTimeOffset before, CancellationToken cancellationToken);

    Task<AssistantNotes> GetNotesAsync(CancellationToken cancellationToken);
}

public sealed record PastConversation(Guid Id, DateTimeOffset StartedAt, IReadOnlyList<ChatMessage> Messages);

/// <summary>Söhbətlər paneldə — qonağın internet ünvanı olmadan.</summary>
public interface IChatReader
{
    /// <summary>Ən yeni söhbətlər, mesajları ilə.</summary>
    Task<IReadOnlyList<PastConversation>> GetLatestAsync(int count, CancellationToken cancellationToken);

    Task<decimal> GetCostAsync(CancellationToken cancellationToken);
}

/// <summary>Söhbətlərin yalnız sayı və xərci — bot üçün. Mətni və ünvanı oxumur.</summary>
public interface IChatTotals
{
    Task<int> CountAsync(DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>Son 30 günün xərci, dollarla.</summary>
    Task<decimal> GetCostAsync(CancellationToken cancellationToken);
}

public interface IAssistantNotesStore
{
    Task<AssistantNotes> GetNotesAsync(CancellationToken cancellationToken);

    /// <summary><c>false</c> — mətni bu arada başqası dəyişib.</summary>
    Task<bool> SaveAsync(AuditEntry audit, CancellationToken cancellationToken);
}

/// <param name="Rules">Köməkçinin bildikləri və qaydaları.</param>
/// <param name="Messages">Söhbət, köhnədən yeniyə; sonuncusu qonağın sualıdır.</param>
/// <param name="AskDiscount">Endirimi sahibkardan soruşmağın yeganə yolu. <c>null</c> — rezervasiya qurulmayıb.</param>
public sealed record AssistantRequest(
    string Rules, IReadOnlyList<ChatMessage> Messages, Func<DiscountWish, Task<string>>? AskDiscount = null);

/// <param name="Total">Qonağın istədiyi məbləğ, bütün gecələr üçün.</param>
public sealed record DiscountWish(UnitId Unit, int Total);

/// <param name="Text"><c>null</c> — köməkçi cavab vermədi.</param>
/// <param name="Cost">Dollarla.</param>
public sealed record AssistantReply(string? Text, decimal Cost);

/// <summary>Dil modeli.</summary>
public interface IAssistant
{
    /// <param name="checkStay">Modelin günləri yoxlamasının yeganə yolu.</param>
    Task<AssistantReply> ReplyAsync(
        AssistantRequest request, Func<StayDates, Task<StayAnswer>> checkStay, CancellationToken cancellationToken);
}

/// <summary>Dil modeli cavab vermədi. Mətndə sual və açar olmur.</summary>
public sealed class AssistantException : Exception
{
    public AssistantException()
    {
    }

    public AssistantException(string message) : base(message)
    {
    }

    public AssistantException(string message, Exception innerException) : base(message, innerException)
    {
    }

    /// <summary>Xətaya qədər çəkilmiş xərc.</summary>
    public decimal Cost { get; init; }
}
