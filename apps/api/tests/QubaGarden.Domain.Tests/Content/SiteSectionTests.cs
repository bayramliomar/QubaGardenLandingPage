using QubaGarden.Domain.Common;
using QubaGarden.Domain.Content;
using Shouldly;

namespace QubaGarden.Domain.Tests.Content;

public sealed class SiteSectionTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static MediaAsset Media(MediaKind kind = MediaKind.Image) =>
        MediaAsset.Create(Guid.NewGuid(), kind, "fayl", 1, Now);

    [Fact]
    public void Deyisiklik_sirani_saxlayir_ve_evvelki_hali_qaytarir()
    {
        var old = Guid.NewGuid();
        var section = SiteSection.Create(SectionKey.Floor1Gallery, [old], Now);
        MediaAsset[] media = [Media(), Media(), Media()];

        var previous = section.Replace(media, "admin", Now.AddDays(1));

        section.MediaIds.ShouldBe(media.Select(m => m.Id));
        section.Version.ShouldBe(2);
        previous.MediaIds.ShouldBe([old]);
    }

    [Fact]
    public void Karusel_bos_qala_bilmez() =>
        Should.Throw<DomainException>(() => SiteSection.Create(SectionKey.Hero, [], Now).Replace([], "admin", Now));

    [Fact]
    public void Mertebenin_videosu_siline_biler()
    {
        var section = SiteSection.Create(SectionKey.Floor1Video, [Guid.NewGuid()], Now);

        section.Replace([], "admin", Now);

        section.MediaIds.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(SectionKey.Floor1Gallery, MediaKind.Video)]
    [InlineData(SectionKey.Floor2Video, MediaKind.Image)]
    [InlineData(SectionKey.About, MediaKind.Image)]
    [InlineData(SectionKey.Floor2Room6, MediaKind.Video)]
    public void Uygunsuz_nov_qebul_edilmir(SectionKey key, MediaKind kind) =>
        Should.Throw<DomainException>(() => SiteSection.Create(key, [], Now).Replace([Media(kind)], "admin", Now));

    [Fact]
    public void Butun_bolmelerin_qaydasi_var()
    {
        foreach (var key in Enum.GetValues<SectionKey>())
        {
            var kind = key is SectionKey.About or SectionKey.Floor1Video or SectionKey.Floor2Video ? MediaKind.Video : MediaKind.Image;
            var section = SiteSection.Create(key, [], Now);

            section.Replace([Media(kind)], "admin", Now);

            section.MediaIds.Count.ShouldBe(1);
        }
    }

    [Fact]
    public void Otaq_saytin_oz_sekillerine_qaytarila_biler()
    {
        var section = SiteSection.Create(SectionKey.Floor1Room1, [Guid.NewGuid()], Now);

        section.Replace([], "admin", Now);

        section.MediaIds.ShouldBeEmpty();
    }

    [Fact]
    public void Eyni_fayl_iki_defe_qoyulmur()
    {
        var media = Media();
        Should.Throw<DomainException>(() => SiteSection.Create(SectionKey.Hero, [], Now).Replace([media, media], "admin", Now));
    }
}
