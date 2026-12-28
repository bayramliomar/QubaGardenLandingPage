using QubaGarden.Domain.Visits;

namespace QubaGarden.Application.Visits;

/// <summary>Girişin vaxtını addımlara bölür — panel və bot üçün eyni hesab.</summary>
internal static class VisitorSteps
{
    /// <summary>Hər addım növbətiyə qədər, sonuncu isə girişin sonuna qədər çəkir: cəmi girişin vaxtına bərabərdir.</summary>
    public static IReadOnlyList<VisitorStep> Of(int seconds, IEnumerable<string> stored)
    {
        // Köhnə girişlərdə bölmə, onda basılan düymədən sonra yazıla bilərdi: eyni saniyədə əvvəl bölmə gəlir.
        List<VisitStep> steps =
        [
            .. stored.Select(VisitStep.Parse).OfType<VisitStep>().OrderBy(step => step.At).ThenBy(step => !step.IsSection),
        ];

        // Birinci addıma qədərki saniyələr səhifənin açılmasıdır və ona aiddir.
        int StartOf(int index) =>
            index == 0 ? 0 : index == steps.Count ? seconds : Math.Min(steps[index].At, seconds);

        return [.. steps.Select((step, index) => new VisitorStep(
            step.IsSection ? VisitNames.OfSection(step.Name) : VisitNames.OfAction(step.Name),
            step.Floor,
            StartOf(index + 1) - StartOf(index),
            !step.IsSection))];
    }
}
