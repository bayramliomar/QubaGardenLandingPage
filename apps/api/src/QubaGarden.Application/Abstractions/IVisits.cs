using QubaGarden.Domain.Common;
using QubaGarden.Domain.Visits;

namespace QubaGarden.Application.Abstractions;

/// <summary>Girişlərin yazılması — yalnız açıq API.</summary>
public interface IVisitStore
{
    Task<SiteVisit?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<int> CountAsync(DateOnly day, CancellationToken cancellationToken);

    Task<bool> IsKnownAsync(DateOnly day, string address, CancellationToken cancellationToken);

    /// <summary>Bu ünvandan <paramref name="since"/>-dən sonra panelə girilib.</summary>
    Task<bool> IsOwnerAsync(string address, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary><c>false</c> — eyni girişi paralel sorğu artıq yaradıb və heç nə yazılmayıb.</summary>
    Task<bool> AddAsync(SiteVisit visit, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>Köhnə girişlərin internet ünvanını silir.</summary>
    Task ForgetAddressesAsync(DateTimeOffset before, CancellationToken cancellationToken);

    Task ForgetOwnerAddressesAsync(DateTimeOffset before, CancellationToken cancellationToken);
}

/// <param name="People">Nəfər: eyni ünvan gündə bir dəfə sayılır.</param>
/// <param name="Visits">Saytın neçə dəfə açıldığı.</param>
public sealed record VisitTotals(int People, int Visits, int AverageSeconds);

public sealed record VisitDay(DateOnly Day, int People);

public sealed record VisitCount(string? Name, int Count);

/// <summary>Bir giriş, baza necə saxlayırsa.</summary>
/// <param name="Address">30 gündən sonra <c>null</c>.</param>
/// <param name="Steps"><see cref="VisitStep"/> mətnləri.</param>
public sealed record StoredVisit(
    Guid Id, DateTimeOffset StartedAt, string? Country, string? Address, int Seconds,
    IReadOnlyList<string> Actions, IReadOnlyList<string> Steps);

/// <summary>Bir giriş, internet ünvanı olmadan — botun oxuya bildiyi qədər.</summary>
public sealed record StoredJourney(
    DateTimeOffset StartedAt, string? Country, int Seconds, IReadOnlyList<string> Actions, IReadOnlyList<string> Steps);

/// <summary>Statistika — panel və bot. Sahibkarın öz girişləri heç birində yoxdur.</summary>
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

    /// <summary>Girişlər, ən yenisi birinci. Botun ünvan sütununa icazəsi yoxdur.</summary>
    /// <param name="country">Yalnız bu ölkə; boş mətn — ölkəsi bilinməyənlər; <c>null</c> — hamısı.</param>
    Task<IReadOnlyList<StoredVisit>> GetVisitsAsync(DateRange days, string? country, int count, CancellationToken cancellationToken);

    /// <summary>Girişlər ünvansız, ən yenisi birinci.</summary>
    Task<IReadOnlyList<StoredJourney>> GetJourneysAsync(DateRange days, int count, CancellationToken cancellationToken);
}
