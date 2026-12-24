using QubaGarden.Domain.Common;
using QubaGarden.Domain.Visits;

namespace QubaGarden.Application.Abstractions;

/// <summary>Girişlərin yazılması — yalnız açıq API.</summary>
public interface IVisitStore
{
    Task<SiteVisit?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<int> CountAsync(DateOnly day, CancellationToken cancellationToken);

    Task<bool> IsKnownAsync(DateOnly day, string address, CancellationToken cancellationToken);

    void Add(SiteVisit visit);

    /// <summary><c>false</c> — eyni girişi paralel sorğu artıq yaradıb və heç nə yazılmayıb.</summary>
    Task<bool> SaveAsync(CancellationToken cancellationToken);

    /// <summary>Köhnə girişlərin internet ünvanını silir.</summary>
    Task ForgetAddressesAsync(DateTimeOffset before, CancellationToken cancellationToken);
}

/// <param name="People">Nəfər: eyni ünvan gündə bir dəfə sayılır.</param>
/// <param name="Visits">Saytın neçə dəfə açıldığı.</param>
public sealed record VisitTotals(int People, int Visits, int AverageSeconds);

public sealed record VisitDay(DateOnly Day, int People);

public sealed record VisitCount(string? Name, int Count);

public sealed record VisitorAddress(string Address, string? Country, int Visits, DateTimeOffset LastVisitAt);

/// <summary>Statistika — panel və bot.</summary>
public interface IVisitReader
{
    /// <summary>Sayılmağa başlanan gün; hələ giriş yoxdursa <c>null</c>.</summary>
    Task<DateOnly?> GetFirstDayAsync(CancellationToken cancellationToken);

    Task<VisitTotals> GetTotalsAsync(DateRange days, CancellationToken cancellationToken);

    /// <summary>Girişsiz günlər siyahıda olmur.</summary>
    Task<IReadOnlyList<VisitDay>> GetDaysAsync(DateRange days, CancellationToken cancellationToken);

    /// <summary>Ölkə üzrə nəfər, çoxdan aza.</summary>
    Task<IReadOnlyList<VisitCount>> GetCountriesAsync(DateRange days, CancellationToken cancellationToken);

    /// <summary>Əməliyyatın edildiyi girişlərin sayı, çoxdan aza.</summary>
    Task<IReadOnlyList<VisitCount>> GetActionsAsync(DateRange days, CancellationToken cancellationToken);

    /// <summary>Ən son gələn ünvanlar. Botun bu sütuna icazəsi yoxdur.</summary>
    Task<IReadOnlyList<VisitorAddress>> GetAddressesAsync(DateRange days, int count, CancellationToken cancellationToken);
}
