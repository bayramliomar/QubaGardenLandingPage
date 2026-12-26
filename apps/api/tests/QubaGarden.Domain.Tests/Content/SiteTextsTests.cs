using QubaGarden.Domain.Common;
using QubaGarden.Domain.Content;
using Shouldly;

namespace QubaGarden.Domain.Tests.Content;

public sealed class SiteTextsTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Dictionary<string, string> Title(string text) => new() { ["az.whyUs.cards.0.title"] = text };

    [Fact]
    public void Deyisiklik_evvelki_metni_qaytarir()
    {
        var texts = SiteTexts.Create(TextGroup.WhyUs, Now);
        texts.Replace(Title("Birinci"), "admin", Now);

        var previous = texts.Replace(Title("İkinci\nsətir"), "admin", Now.AddDays(1));

        texts.Values.ShouldBe(Title("İkinci\nsətir"));
        texts.Version.ShouldBe(3);
        previous.Values.ShouldBe(Title("Birinci"));
    }

    [Theory]
    [InlineData("az.hero.title")]
    [InlineData("it.hero.title")]
    [InlineData("ar.hero.title")]
    [InlineData("de.whyUs.title")]
    [InlineData("all.whyUs.title")]
    [InlineData("whyUs.title")]
    [InlineData("az.whyUs")]
    [InlineData("az.whyUs.title\n")]
    [InlineData("az.whyUs.__proto__")]
    public void Basqa_hisseye_aid_acar_qebul_edilmir(string key) =>
        Should.Throw<DomainException>(() =>
            SiteTexts.Create(TextGroup.WhyUs, Now).Replace(new Dictionary<string, string> { [key] = "x" }, "admin", Now));

    [Theory]
    [InlineData(" ")]
    [InlineData("a\u0000b")]
    public void Bos_ve_gorunmeyen_metn_qebul_edilmir(string text) =>
        Should.Throw<DomainException>(() => SiteTexts.Create(TextGroup.WhyUs, Now).Replace(Title(text), "admin", Now));

    [Theory]
    [InlineData("+994501234567", true)]
    [InlineData("0501234567", false)]
    [InlineData("+994 50 123 45 67", false)]
    [InlineData("+994501234567\n", false)]
    [InlineData("+99450?text=x", false)]
    public void Nomre_yalniz_olke_kodu_ile_qebul_edilir(string number, bool accepted)
    {
        var contact = SiteTexts.Create(TextGroup.Contact, Now);
        void Change() => contact.Replace(new Dictionary<string, string> { ["all.contact.phone"] = number }, "admin", Now);

        if (accepted)
        {
            Change();
            contact.Values["all.contact.phone"].ShouldBe(number);
        }
        else
        {
            Should.Throw<DomainException>(Change);
        }
    }

    [Fact]
    public void Heddinden_uzun_metn_qebul_edilmir() =>
        Should.Throw<DomainException>(() => SiteTexts.Create(TextGroup.WhyUs, Now)
            .Replace(Title(new string('a', SiteTexts.MaxLength + 1)), "admin", Now));

    [Fact]
    public void Deyisiklik_saytda_bir_deqiqe_sonra_gorunur()
    {
        var texts = SiteTexts.Create(TextGroup.WhyUs, Now.AddDays(-1));
        var previous = texts.Replace(Title("Yeni"), "admin", Now);

        texts.PublishedValues([previous], Now.AddSeconds(59)).ShouldBeEmpty();
        texts.PublishedValues([previous], Now.AddSeconds(60)).ShouldBe(Title("Yeni"));
    }
}
