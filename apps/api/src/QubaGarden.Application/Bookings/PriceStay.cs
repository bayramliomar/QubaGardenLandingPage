using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Availability;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Bookings;

/// <param name="Account">Behin göndəriləcəyi hesab, qonağa göstərildiyi kimi.</param>
/// <param name="Holidays">Ramazan və Qurban günləri: hər il dəyişir.</param>
public sealed record BookingSettings(string Account, IReadOnlySet<DateOnly> Holidays);

/// <param name="Nights">Hər gecənin adi qiyməti.</param>
/// <param name="Total">Ödəniləcək məbləğ. Sahibkar endirimi qəbul edibsə, gecələrin cəmindən azdır.</param>
public sealed record StayPrice(IReadOnlyList<int> Nights, int Total);

/// <summary>Qalmanın qiyməti. Onu dil modeli yox, bu sinif deyir.</summary>
public sealed class PriceStay(GetAvailability availability, IDiscountStore discounts, BookingSettings settings)
{
    /// <param name="conversationId">Bu söhbətdə qəbul edilmiş endirim nəzərə alınır.</param>
    public async Task<IReadOnlyDictionary<UnitId, StayPrice>> ExecuteAsync(
        DateRange stay, Guid? conversationId, CancellationToken cancellationToken = default)
    {
        // Həftənin doluluğu bilinsin deyə bazar ertəsindən bazara qədər tam həftələr oxunur.
        var weeks = new DateRange(NightPrices.MondayOf(stay.Start), NightPrices.MondayOf(stay.End.AddDays(-1)).AddDays(7));
        var occupied = (await availability.ForAllUnitsAsync(weeks, cancellationToken).ConfigureAwait(false))
            .ToDictionary(unit => unit.Unit, unit => unit.OccupiedRanges);
        var asked = conversationId is { } id
            ? await discounts.GetAsync(id, cancellationToken).ConfigureAwait(false)
            : [];

        return UnitHierarchy.All.ToDictionary(unit => unit, unit =>
        {
            var nights = NightPrices.Of(unit, stay, occupied, settings.Holidays);
            var accepted = asked.Where(request => request.IsAccepted == true && request.Unit == unit && request.Range == stay)
                .Select(request => request.WantedTotal);
            return new StayPrice(nights, accepted.Append(nights.Sum()).Min());
        });
    }
}
