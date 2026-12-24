using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Abstractions;

/// <summary>Elan üçün ixrac tokeni yaradır.</summary>
public interface IExportTokenWriter
{
    /// <summary>
    /// Yeni token yaradıb açıq mətnini <b>bir dəfə</b> qaytarır; bazada yalnız hash-i qalır.
    /// </summary>
    /// <remarks>
    /// Elanın tokeni artıq varsa istisna atır: dəyişsəydi, platformaya yapışdırılmış
    /// link səssizcə işləməz olardı (rotasiya ayrıca təsdiq tələb edir).
    /// </remarks>
    Task<string> IssueAsync(Channel channel, UnitId unit, CancellationToken cancellationToken);
}
