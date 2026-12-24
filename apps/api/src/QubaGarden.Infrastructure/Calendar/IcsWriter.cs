using System.Globalization;
using System.Text;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Export;

namespace QubaGarden.Infrastructure.Calendar;

/// <summary>İxrac təqvimini iCal (RFC 5545) mətni kimi yazır.</summary>
/// <remarks>
/// Yalnız dolu tarixlər yazılır: qonaq adı, qiymət və rezervasiyanın hansı platformadan
/// gəldiyi təqvimə düşmür.
/// </remarks>
public sealed class IcsWriter : IIcsWriter
{
    /// <inheritdoc />
    public string Write(ChannelFeed feed, DateTimeOffset generatedAt)
    {
        ArgumentNullException.ThrowIfNull(feed);

        var stamp = generatedAt.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        var text = new StringBuilder();

        Line("BEGIN:VCALENDAR");
        Line("VERSION:2.0");
        Line("PRODID:-//Quba Garden Resort//Calendar//EN");
        Line("CALSCALE:GREGORIAN");
        Line("METHOD:PUBLISH");

        foreach (var range in feed.BusyRanges)
        {
            var start = Date(range.Start);
            var end = Date(range.End);

            Line("BEGIN:VEVENT");
            // Eyni aralıq hər sorğuda eyni UID alır — platforma onu yeni hadisə saymır.
            Line($"UID:{(int)feed.Unit}-{start}-{end}@qubagarden.com");
            Line($"DTSTAMP:{stamp}");
            Line($"DTSTART;VALUE=DATE:{start}");
            Line($"DTEND;VALUE=DATE:{end}");
            Line("SUMMARY:Not available");
            Line("END:VEVENT");
        }

        Line("END:VCALENDAR");
        return text.ToString();

        // iCal sətir sonu platformadan asılı olmayaraq CRLF-dir.
        void Line(string value) => text.Append(value).Append("\r\n");
    }

    private static string Date(DateOnly date) => date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
}
