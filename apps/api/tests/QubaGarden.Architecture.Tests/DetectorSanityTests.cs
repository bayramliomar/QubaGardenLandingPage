using NetArchTest.Rules;
using QubaGarden.Api.Architecture.Tests.Support;
using Shouldly;
using Xunit;

namespace QubaGarden.Api.Architecture.Tests;

/// <summary>
/// Qoruyucu testlər: NetArchTest-in asılılığı doğrudan görə bildiyini yoxlayır.
/// </summary>
/// <remarks>
/// Bunlar olmasa, aşkarlayıcı səssizcə sınsa (paket versiyası, TFM, trimming),
/// <see cref="LayerDependencyTests"/> həmişə yaşıl qalar və heç nəyi qorumaz.
/// </remarks>
public sealed class DetectorSanityTests
{
    [Fact]
    public void Askarlayici_movcud_asililigi_gorur()
    {
        // Infrastructure EF Core-dan AÇIQ şəkildə asılıdır.
        // Bu test keçmirsə, qat testlərinin yaşıl olması heç nə ifadə etmir.
        var hasEf = Types.InAssembly(Layers.Infrastructure)
            .That()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetTypes();

        hasEf.ShouldNotBeEmpty(
            "NetArchTest Infrastructure-da EF Core asılılığını görmür — " +
            "deməli aşkarlayıcı işləmir və qat testləri saxta yaşıldır.");
    }

    [Fact]
    public void Askarlayici_olmayan_asililigi_uydurmur()
    {
        var fake = Types.InAssembly(Layers.Domain)
            .That()
            .HaveDependencyOn("Totally.Nonexistent.Package")
            .GetTypes();

        fake.ShouldBeEmpty();
    }
}
