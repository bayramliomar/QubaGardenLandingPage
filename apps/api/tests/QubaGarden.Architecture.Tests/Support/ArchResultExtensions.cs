using NetArchTest.Rules;
using Shouldly;

namespace QubaGarden.Api.Architecture.Tests.Support;

internal static class ArchResultExtensions
{
    /// <summary>Qayda pozulubsa, hansı tiplərin pozduğunu açıq şəkildə göstərir.</summary>
    public static void ShouldSatisfyRule(this TestResult result, string rule)
    {
        var offenders = result.FailingTypeNames is null
            ? string.Empty
            : string.Join(", ", result.FailingTypeNames);

        result.IsSuccessful.ShouldBeTrue(
            $"Arxitektura qaydası pozuldu: {rule}{Environment.NewLine}" +
            $"Pozan tiplər: {offenders}{Environment.NewLine}" +
            "Testi dəyişmə — kodu düzəlt (CLAUDE.md).");
    }
}
