using NetArchTest.Rules;
using QubaGarden.Api.Architecture.Tests.Support;
using Shouldly;
using Xunit;

namespace QubaGarden.Api.Architecture.Tests;

/// <summary>
/// Asılılıq həmişə içəriyə: <c>Api → Infrastructure → Application → Domain</c>.
/// </summary>
/// <remarks>
/// Bu testlər pozulanda <b>kod düzəldilir, test yox</b> (CLAUDE.md).
/// Testi zəiflətmək problemi gizlədir — qat sərhədi bir dəfə deşilsə, geri qaytarmaq bahadır.
/// </remarks>
public sealed class LayerDependencyTests
{
    [Fact]
    public void Domain_hec_bir_daxili_qatdan_asili_deyil()
    {
        var result = Types.InAssembly(Layers.Domain)
            .Should()
            .NotHaveDependencyOnAny(Layers.ApplicationNamespace, Layers.InfrastructureNamespace, Layers.ApiNamespace)
            .GetResult();

        result.ShouldSatisfyRule("Domain heç bir daxili qatdan asılı deyil");
    }

    [Fact]
    public void Domain_xarici_karkaslardan_asili_deyil()
    {
        // Domain saf olmalıdır: nə EF, nə ASP.NET, nə HttpClient, nə Npgsql.
        // Əks halda biznes məntiqi bazasız test edilə bilməz.
        var result = Types.InAssembly(Layers.Domain)
            .Should()
            .NotHaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                "Microsoft.Extensions.DependencyInjection",
                "Npgsql",
                "System.Net.Http",
                "System.Data")
            .GetResult();

        result.ShouldSatisfyRule("Domain xarici karkaslardan asılı deyil");
    }

    [Fact]
    public void Application_infrastructure_ve_api_den_asili_deyil()
    {
        var result = Types.InAssembly(Layers.Application)
            .Should()
            .NotHaveDependencyOnAny(Layers.InfrastructureNamespace, Layers.ApiNamespace)
            .GetResult();

        result.ShouldSatisfyRule("Application, Infrastructure və Api-dən asılı deyil");
    }

    [Fact]
    public void Application_verilenler_bazasi_detallarindan_asili_deyil()
    {
        var result = Types.InAssembly(Layers.Application)
            .Should()
            .NotHaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Npgsql")
            .GetResult();

        result.ShouldSatisfyRule("Application verilənlər bazası detallarından asılı deyil");
    }

    [Fact]
    public void Infrastructure_api_den_asili_deyil()
    {
        var result = Types.InAssembly(Layers.Infrastructure)
            .Should()
            .NotHaveDependencyOn(Layers.ApiNamespace)
            .GetResult();

        result.ShouldSatisfyRule("Infrastructure, Api-dən asılı deyil");
    }

    [Fact]
    public void Butun_qatlar_yuklenib()
    {
        // Mühafizə: assembly adı dəyişsə, yuxarıdakı testlər səssizcə boş keçərdi.
        foreach (var assembly in new[] { Layers.Domain, Layers.Application, Layers.Infrastructure, Layers.Api })
        {
            Types.InAssembly(assembly).GetTypes().ShouldNotBeEmpty();
        }
    }
}
