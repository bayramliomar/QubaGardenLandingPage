namespace QubaGarden.Domain.Visits;

/// <summary>Saytın bir dəfə açılması. Ad və əlaqə yoxdur; internet ünvanı müvəqqətidir.</summary>
public sealed class SiteVisit
{
    /// <summary>Bundan sonra ünvan silinir, saylar qalır.</summary>
    public static readonly TimeSpan AddressLifetime = TimeSpan.FromDays(30);

    /// <summary>Açıq unudulmuş səhifə ortalamanı pozmamalıdır.</summary>
    public const int MaxSeconds = 2 * 60 * 60;

    /// <summary>Saxta sorğu bazanı doldurmasın.</summary>
    public const int MaxSteps = 60;

    private SiteVisit()
    {
    }

    /// <summary>Brauzerin səhifə açılanda yaratdığı təsadüfi nömrə; cihazda saxlanılmır.</summary>
    public Guid Id { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    /// <summary>Bakı vaxtı ilə gün.</summary>
    public DateOnly Day { get; private set; }

    /// <summary>İki hərfli kod; bilinmirsə <c>null</c>.</summary>
    public string? Country { get; private set; }

    public string? Address { get; private set; }

    /// <summary>Bu ünvandan həmin gün ilk giriş. "Neçə nəfər" bununla sayılır və ünvan silinəndən sonra da qalır.</summary>
    public bool IsNewPerson { get; private set; }

    /// <summary>Sahibkarın öz girişi: statistikada sayılmır.</summary>
    public bool IsOwner { get; private set; }

    /// <summary>Səhifənin ekranda olduğu vaxt.</summary>
    public int Seconds { get; private set; }

    public List<string> Actions { get; private set; } = [];

    /// <summary>Saytdakı yolu, <see cref="VisitStep"/> mətni kimi. 27.12.2026-dan əvvəlki girişlərdə boşdur.</summary>
    public List<string> Steps { get; private set; } = [];

    public static SiteVisit Start(
        Guid id, DateTimeOffset now, DateOnly day, string? country, string? address, bool isNewPerson, bool isOwner) => new()
    {
        Id = id,
        StartedAt = now,
        Day = day,
        Country = NormalizeCountry(country),
        Address = address,
        IsNewPerson = isNewPerson,
        IsOwner = isOwner,
    };

    /// <summary>Brauzer həmişə cəmi göndərir: təkrar və ya gec gələn sorğu nəticəni azaltmır və ikiqat saymır.</summary>
    public void Update(int seconds, IEnumerable<string> actions, IEnumerable<string> steps)
    {
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(steps);

        Seconds = Math.Max(Seconds, Math.Clamp(seconds, 0, MaxSeconds));
        Actions = [.. Actions.Union(actions.Where(VisitActions.All.Contains))];

        // Addımlar yalnız artır: qısa siyahı gec gələn köhnə sorğudur.
        List<string> known = [.. steps.Take(MaxSteps).Where(step => VisitStep.Parse(step) is not null)];
        if (known.Count > Steps.Count)
        {
            Steps = known;
        }
    }

    /// <summary>Cloudflare bilinməyən ölkəyə <c>XX</c>, Tor-a <c>T1</c> yazır.</summary>
    private static string? NormalizeCountry(string? country) =>
        country is [>= 'A' and <= 'Z', >= 'A' and <= 'Z'] and not "XX" ? country : null;
}

/// <summary>Saytda sayılan əməliyyatlar. Siyahıdan kənar ad yazılmır.</summary>
public static class VisitActions
{
    public const string BookingRequest = "bookingRequest";
    public const string WhatsApp = "whatsapp";
    public const string Phone = "phone";
    public const string Airbnb = "airbnb";
    public const string Instagram = "instagram";
    public const string Map = "map";
    public const string Dates = "dates";
    public const string Photos = "photos";
    public const string Video = "video";
    public const string RoomPhotos = "roomPhotos";
    public const string Floor = "floor";
    public const string Model = "model";
    public const string ModelFullScreen = "modelFullScreen";
    public const string Chat = "chat";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        BookingRequest, WhatsApp, Phone, Airbnb, Instagram, Map, Dates, Photos, Video,
        RoomPhotos, Floor, Model, ModelFullScreen, Chat,
    };
}
