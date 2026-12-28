using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Visits;
using QubaGarden.Domain.Common;
using Shouldly;

namespace QubaGarden.Application.Tests;

/// <summary>Paneldə bir girişin addımları: vaxt nəyə sərf olunub.</summary>
public sealed class GetVisitorsTests
{
    private sealed class Reader(StoredVisit visit) : IVisitReader
    {
        public Task<IReadOnlyList<StoredVisit>> GetVisitsAsync(DateRange days, string? country, int count, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StoredVisit>>([visit]);

        public Task<IReadOnlyList<StoredJourney>> GetJourneysAsync(DateRange days, int count, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<DateOnly?> GetFirstDayAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<VisitTotals> GetTotalsAsync(DateRange days, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<VisitDay>> GetDaysAsync(DateRange days, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<VisitCount>> GetCountriesAsync(DateRange days, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<VisitCount>> GetActionsAsync(DateRange days, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private static async Task<IReadOnlyList<VisitorStep>> StepsOfAsync(int seconds, params string[] steps)
    {
        var visit = new StoredVisit(Guid.NewGuid(), DateTimeOffset.UnixEpoch, "AZ", null, seconds, [], steps);
        var today = new DateOnly(2026, 12, 28);
        return (await new GetVisitors(new Reader(visit)).ExecuteAsync(new DateRange(today, today.AddDays(1)), null)).ShouldHaveSingleItem().Steps;
    }

    [Fact]
    public async Task Basilan_duymeden_sonraki_vaxt_da_gorunur()
    {
        var steps = await StepsOfAsync(75, "3 floors", "6 video:floor1");

        steps.ShouldBe([
            new VisitorStep("Evimiz bölməsi", null, 6, IsAction: false),
            new VisitorStep("Videoya baxmaq", "floor1", 69, IsAction: true),
        ]);
    }

    [Fact]
    public async Task Eyni_saniyede_evvel_bolme_gelir()
    {
        var steps = await StepsOfAsync(65, "1 hero", "61 model", "61 floors", "65 photos:floor1");

        steps.Select(step => (step.Name, step.Seconds)).ShouldBe([
            ("Ana səhifə", 61), ("Evimiz bölməsi", 0), ("3D evi gəzmək", 4), ("Mərtəbənin şəkillərinə baxmaq", 0),
        ]);
    }

    [Theory]
    [InlineData(94, "1 hero", "11 booking", "14 dates", "40 floors", "52 model", "89 video:floor1")]
    [InlineData(20, "2 partnership")]
    [InlineData(10, "1 hero", "8 floors", "12 video", "15 floors")]
    public async Task Addimlarin_cemi_girisin_vaxtina_beraberdir(int seconds, params string[] steps)
    {
        var result = await StepsOfAsync(seconds, steps);

        result.Count.ShouldBe(steps.Length);
        result.Sum(step => step.Seconds).ShouldBe(seconds);
        result.ShouldAllBe(step => step.Seconds >= 0);
    }
}
