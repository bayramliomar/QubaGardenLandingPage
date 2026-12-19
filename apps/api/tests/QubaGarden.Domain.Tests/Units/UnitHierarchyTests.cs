using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;
using Xunit;

namespace QubaGarden.Domain.Tests.Units;

/// <summary>
/// Layihənin ən vacib qaydası: <c>WholeHouse ⊃ { Floor1, Floor2 }</c>,
/// qardaşlar bir-birinə təsir etmir.
/// </summary>
public sealed class UnitHierarchyTests
{
    [Fact]
    public void Butun_bolmeler_sadalanir()
    {
        UnitHierarchy.All.ShouldBe([UnitId.Floor1, UnitId.Floor2, UnitId.WholeHouse], ignoreOrder: true);
    }

    [Fact]
    public void Butun_ev_her_iki_mertebeni_ehate_edir()
    {
        UnitHierarchy.Children(UnitId.WholeHouse)
            .ShouldBe([UnitId.Floor1, UnitId.Floor2], ignoreOrder: true);
    }

    [Theory]
    [InlineData(UnitId.Floor1)]
    [InlineData(UnitId.Floor2)]
    public void Mertebelerin_ovladi_yoxdur(UnitId floor)
    {
        UnitHierarchy.Children(floor).ShouldBeEmpty();
        UnitHierarchy.Descendants(floor).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(UnitId.Floor1)]
    [InlineData(UnitId.Floor2)]
    public void Her_mertebenin_valideyni_butun_evdir(UnitId floor)
    {
        UnitHierarchy.Parents(floor).ShouldBe([UnitId.WholeHouse]);
        UnitHierarchy.Ancestors(floor).ShouldBe([UnitId.WholeHouse]);
    }

    [Fact]
    public void Butun_evin_valideyni_yoxdur()
    {
        UnitHierarchy.Parents(UnitId.WholeHouse).ShouldBeEmpty();
        UnitHierarchy.Ancestors(UnitId.WholeHouse).ShouldBeEmpty();
    }

    // ---- Doluluq mənbələri: sənədlənmiş cədvəlin birbaşa yoxlanışı ----

    [Fact]
    public void Birinci_mertebenin_doluluguna_ozu_ve_butun_ev_tesir_edir()
    {
        UnitHierarchy.OccupancySources(UnitId.Floor1)
            .ShouldBe([UnitId.Floor1, UnitId.WholeHouse], ignoreOrder: true);
    }

    [Fact]
    public void Ikinci_mertebenin_doluluguna_ozu_ve_butun_ev_tesir_edir()
    {
        UnitHierarchy.OccupancySources(UnitId.Floor2)
            .ShouldBe([UnitId.Floor2, UnitId.WholeHouse], ignoreOrder: true);
    }

    [Fact]
    public void Butun_evin_doluluguna_ozu_ve_her_iki_mertebe_tesir_edir()
    {
        UnitHierarchy.OccupancySources(UnitId.WholeHouse)
            .ShouldBe([UnitId.WholeHouse, UnitId.Floor1, UnitId.Floor2], ignoreOrder: true);
    }

    [Theory]
    [InlineData(UnitId.Floor1, UnitId.Floor2)]
    [InlineData(UnitId.Floor2, UnitId.Floor1)]
    public void Qardaslar_bir_birine_tesir_etmir(UnitId occupied, UnitId sibling)
    {
        // Bu, bütün sinxronizasiya məntiqinin dayandığı qaydadır.
        // Pozulsa, bir mərtəbə tutulanda digəri də səhvən bağlanar.
        UnitHierarchy.OccupancySources(sibling).ShouldNotContain(occupied);
    }

    [Fact]
    public void Her_bolme_oz_dolulugunun_menbeyidir()
    {
        foreach (var unit in UnitHierarchy.All)
        {
            UnitHierarchy.OccupancySources(unit).ShouldContain(unit);
        }
    }

    [Fact]
    public void Namelum_bolme_redd_edilir()
    {
        var act = () => UnitHierarchy.OccupancySources((UnitId)99);
        Should.Throw<DomainException>(act);
    }

    [Fact]
    public void Enum_deyerleri_dondurulub()
    {
        // Bu dəyərlər DB-dədir. Dəyişsə, mövcud bloklar yanlış bölməyə bağlanar.
        ((int)UnitId.Floor1).ShouldBe(1);
        ((int)UnitId.Floor2).ShouldBe(2);
        ((int)UnitId.WholeHouse).ShouldBe(3);
    }
}
