using QubaGarden.Domain.Units;

namespace QubaGarden.Domain.Audit;

/// <summary>Təqvimə hər toxunuş. <b>Append-only</b> — yazıldıqdan sonra dəyişmir və silinmir.</summary>
public sealed class AuditEntry
{
    private AuditEntry(
        Guid id,
        string action,
        UnitId? unit,
        string actor,
        string details,
        DateTimeOffset occurredAt)
    {
        Id = id;
        Action = action;
        Unit = unit;
        Actor = actor;
        Details = details;
        OccurredAt = occurredAt;
    }

    /// <summary>EF Core üçün.</summary>
    private AuditEntry()
    {
        Action = string.Empty;
        Actor = string.Empty;
        Details = string.Empty;
    }

    public Guid Id { get; private set; }

    /// <summary>Məsələn <c>block.created</c>, <c>block.removed</c>, <c>sync.failed</c>.</summary>
    public string Action { get; private set; }

    public UnitId? Unit { get; private set; }

    /// <summary>Kim: admin istifadəçi adı, <c>system</c>, yaxud kanal adı.</summary>
    public string Actor { get; private set; }

    /// <summary>Struktursuz izah. <b>Sirr yazılmır</b> — token, URL, parol heç vaxt.</summary>
    public string Details { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public static AuditEntry Record(
        string action,
        string actor,
        string details,
        DateTimeOffset occurredAt,
        UnitId? unit = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);

        return new AuditEntry(Guid.CreateVersion7(occurredAt), action, unit, actor, details ?? string.Empty, occurredAt);
    }
}
