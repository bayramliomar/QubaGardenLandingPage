using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using QubaGarden.Application.Abstractions;

namespace QubaGarden.Infrastructure.Diagnostics;

/// <summary>
/// Xətalar qovluğu: hər xəta ayrıca fayldır, bot göndərəndən sonra silir.
/// Baza yox, fayl — baza işləməyəndə də xəbər getməlidir.
/// </summary>
internal sealed partial class ErrorReportDirectory(string path) : IErrorReports
{
    public const string PathSetting = "Errors:Path";

    private const int MaxPending = 200;

    private const int MaxTextLength = 600;

    public ErrorReportDirectory(IConfiguration configuration)
        : this(configuration[PathSetting] ?? throw new InvalidOperationException($"{PathSetting} təyin edilməyib."))
    {
    }

    /// <summary>Heç vaxt istisna atmır: xətanın bildirilməməsi proqramı dayandırmamalıdır.</summary>
    public void Write(string service, string text, DateTimeOffset now)
    {
        try
        {
            if (Directory.EnumerateFiles(path).Take(MaxPending).Count() == MaxPending)
            {
                return;
            }

            var id = $"{Guid.CreateVersion7(now):N}.json";
            var file = Path.Combine(path, id);
            File.WriteAllText(file + ".part", JsonSerializer.Serialize(new ErrorReport(id, service, Clean(text), now)));
            File.Move(file + ".part", file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
        }
    }

    public async Task<IReadOnlyList<ErrorReport>> GetPendingAsync(CancellationToken cancellationToken)
    {
        var reports = new List<ErrorReport>();

        foreach (var file in Directory.EnumerateFiles(path, "*.json").Order(StringComparer.Ordinal))
        {
            try
            {
                if (JsonSerializer.Deserialize<ErrorReport>(await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false)) is { } report)
                {
                    // Ad fayldan götürülür: məzmundakı ada görə başqa fayl silinə bilməz.
                    reports.Add(report with { Id = Path.GetFileName(file) });
                }
            }
            catch (JsonException)
            {
                File.Delete(file);
            }
        }

        return reports;
    }

    public void Remove(IEnumerable<ErrorReport> reports)
    {
        ArgumentNullException.ThrowIfNull(reports);

        foreach (var report in reports)
        {
            File.Delete(Path.Combine(path, report.Id));
        }
    }

    /// <summary>Ünvan və tokenə oxşayan hər şey çıxarılır: mətn serverdən kənara gedir.</summary>
    internal static string Clean(string text)
    {
        var clean = Token().Replace(Address().Replace(text, "[ünvan]"), "[gizli]");
        return clean.Length > MaxTextLength ? clean[..MaxTextLength] + "…" : clean;
    }

    [GeneratedRegex(@"\b[a-z][a-z0-9+.-]*://\S+", RegexOptions.IgnoreCase)]
    private static partial Regex Address();

    [GeneratedRegex(@"(?=[A-Za-z_\-:]*\d)[A-Za-z0-9_\-:]{20,}")]
    private static partial Regex Token();
}
