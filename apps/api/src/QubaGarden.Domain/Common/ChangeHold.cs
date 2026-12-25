namespace QubaGarden.Domain.Common;

/// <summary>
/// Paneldəki dəyişiklik bu müddətdən sonra sayta və platformalara çıxır — sahibkar fikrini dəyişə bilsin.
/// </summary>
public static class ChangeHold
{
    public static readonly TimeSpan Delay = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Saytda görünən hal: <see cref="Delay"/> qədər dəyişmədən qalmış sonuncu hal.
    /// Bu müddətdə geri alınan dəyişiklik saytda heç vaxt görünmür.
    /// </summary>
    /// <param name="revisions">Əvvəlki hallar və onların əvəz olunduğu vaxt.</param>
    public static T Published<T>(
        T current, DateTimeOffset updatedAt, IEnumerable<(DateTimeOffset ReplacedAt, T Value)> revisions, DateTimeOffset now)
    {
        if (now - updatedAt >= Delay)
        {
            return current;
        }

        var newestFirst = revisions.OrderByDescending(revision => revision.ReplacedAt).ToList();

        for (var i = 0; i < newestFirst.Count; i++)
        {
            var isOldest = i == newestFirst.Count - 1;
            if (isOldest || newestFirst[i].ReplacedAt - newestFirst[i + 1].ReplacedAt >= Delay)
            {
                return newestFirst[i].Value;
            }
        }

        return current;
    }
}
