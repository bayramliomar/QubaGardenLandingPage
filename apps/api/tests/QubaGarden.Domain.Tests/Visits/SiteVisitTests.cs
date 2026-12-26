using QubaGarden.Domain.Visits;
using Shouldly;

namespace QubaGarden.Domain.Tests.Visits;

public sealed class SiteVisitTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 8, 0, 0, TimeSpan.Zero);

    private static SiteVisit Start(string? country = "AZ") =>
        SiteVisit.Start(Guid.NewGuid(), Now, new DateOnly(2027, 1, 10), country, "203.0.113.5", isNewPerson: true, isOwner: false);

    [Fact]
    public void Gec_gelen_sorgu_vaxti_azaltmir_emeliyyati_ikiqat_saymir()
    {
        var visit = Start();

        visit.Update(40, [VisitActions.WhatsApp, "uydurma"], []);
        visit.Update(10, [VisitActions.WhatsApp, VisitActions.Phone], []);

        visit.Seconds.ShouldBe(40);
        visit.Actions.ShouldBe([VisitActions.WhatsApp, VisitActions.Phone]);
    }

    [Fact]
    public void Uc_olculu_evle_bagli_emeliyyatlar_sayilir()
    {
        var visit = Start();

        visit.Update(5, ["model", "modelFullScreen", "roomPhotos", "floor"], []);

        visit.Actions.Count.ShouldBe(4);
    }

    [Fact]
    public void Addimlar_yalniz_artir_ve_yad_addim_yazilmir()
    {
        var visit = Start();

        visit.Update(5, [], ["0 hero", "3 floors", "4 photos:floor2", "4 <script>", "9 hack", "5 photos:attic"]);
        visit.Update(5, [], ["0 hero"]);

        visit.Steps.ShouldBe(["0 hero", "3 floors", "4 photos:floor2"]);
        VisitStep.Parse(visit.Steps[2]).ShouldBe(new VisitStep(4, "photos", "floor2"));
    }

    [Fact]
    public void Addimlarin_sayi_heddi_asmir()
    {
        var visit = Start();

        visit.Update(5, [], Enumerable.Range(0, 500).Select(second => $"{second} hero"));

        visit.Steps.Count.ShouldBe(SiteVisit.MaxSteps);
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(int.MaxValue, SiteVisit.MaxSeconds)]
    public void Agilsiz_vaxt_hedde_salinir(int sent, int expected)
    {
        var visit = Start();

        visit.Update(sent, [], []);

        visit.Seconds.ShouldBe(expected);
    }

    [Theory]
    [InlineData("TR", "TR")]
    [InlineData("XX", null)]
    [InlineData("T1", null)]
    [InlineData("<script>", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Yalniz_heqiqi_olke_kodu_yazilir(string? sent, string? expected) => Start(sent).Country.ShouldBe(expected);
}
