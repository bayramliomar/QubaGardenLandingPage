using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Partnership;
using Shouldly;

namespace QubaGarden.Application.Tests;

/// <summary>"Əməkdaşlıq" səhifəsindən maillə göndərmək.</summary>
public sealed class OfferTests
{
    private const string Visitor = "203.0.113.5";

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Time { get; set; } = new(2027, 1, 10, 8, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Time;
    }

    private sealed class Mail : IOfferMail
    {
        public List<Offer> Sent { get; } = [];

        public Task SendAsync(Offer offer, CancellationToken cancellationToken)
        {
            Sent.Add(offer);
            return Task.CompletedTask;
        }
    }

    private readonly Clock _clock = new();
    private readonly Mail _mail = new();

    private static Offer? Valid() => Offer.TryCreate("together", " Test\nAdı ", " test@example.com ", "Qonaq gətirirəm.\u200B\n10 nəfər");

    [Fact]
    public async Task Teklif_temizlenib_gonderilir()
    {
        (await new SendOffer(_mail, new OfferLimits(_clock)).ExecuteAsync(Valid(), Visitor)).ShouldBe(OfferOutcome.Sent);

        var offer = _mail.Sent.ShouldHaveSingleItem();
        offer.Topic.ShouldBe("Bizim evlə əməkdaşlıq");
        offer.Name.ShouldBe("Test Adı");
        offer.Email.ShouldBe("test@example.com");
        offer.Text.ShouldBe("Qonaq gətirirəm.\n10 nəfər");
    }

    [Theory]
    [InlineData("basqa", "Ad", "a@example.com", "Mətn")]
    [InlineData(null, "Ad", "a@example.com", "Mətn")]
    [InlineData("rental", " ", "a@example.com", "Mətn")]
    [InlineData("rental", "Ad", "a@example.com", "\u200B")]
    [InlineData("rental", "Ad", null, "Mətn")]
    [InlineData("rental", "Ad", "a.example.com", "Mətn")]
    [InlineData("rental", "Ad", "a@localhost", "Mətn")]
    [InlineData("rental", "Ad", "a@example.com,b@example.com", "Mətn")]
    [InlineData("rental", "Ad", "a@example.com\r\nBcc: b@example.com", "Mətn")]
    [InlineData("rental", "Ad", "Ad <a@example.com>", "Mətn")]
    public async Task Sehv_melumat_gonderilmir(string? topic, string? name, string? email, string? text)
    {
        var offer = Offer.TryCreate(topic, name, email, text);

        (await new SendOffer(_mail, new OfferLimits(_clock)).ExecuteAsync(offer, Visitor)).ShouldBe(OfferOutcome.Invalid);
        _mail.Sent.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(80, 1000, true)]
    [InlineData(81, 1000, false)]
    [InlineData(80, 1001, false)]
    public void Uzunluq_heddi_var(int name, int text, bool isValid) =>
        (Offer.TryCreate("digital", new string('a', name), "a@example.com", new string('b', text)) is not null).ShouldBe(isValid);

    [Fact]
    public async Task Bir_adam_gunde_5_mektub_gondere_bilir()
    {
        var limits = new OfferLimits(_clock);
        for (var i = 0; i < OfferLimits.PerVisitor; i++)
        {
            (await new SendOffer(_mail, limits).ExecuteAsync(Valid(), Visitor)).ShouldBe(OfferOutcome.Sent);
        }

        (await new SendOffer(_mail, limits).ExecuteAsync(Valid(), Visitor)).ShouldBe(OfferOutcome.LimitReached);
        (await new SendOffer(_mail, limits).ExecuteAsync(Valid(), "203.0.113.6")).ShouldBe(OfferOutcome.Sent);

        _clock.Time += TimeSpan.FromDays(1);
        (await new SendOffer(_mail, limits).ExecuteAsync(Valid(), Visitor)).ShouldBe(OfferOutcome.Sent);
    }

    [Fact]
    public void Hamidan_birlikde_gunde_50_mektub_qebul_edilir()
    {
        var limits = new OfferLimits(_clock);

        Enumerable.Range(0, OfferLimits.PerDay + 1).Count(i => limits.TryTake($"203.0.113.{i}")).ShouldBe(OfferLimits.PerDay);
    }
}
