using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Availability;

/// <summary>Platformada bağlı günün hansı bölmələri bağladığı.</summary>
public static class Closures
{
    /// <summary>Bölmənin özündəki və içindəki elanlarda bağlı günlər.</summary>
    /// <remarks>
    /// Bütün evin bağlı günü mərtəbəyə keçmir: Airbnb onu digər mərtəbənin rezervasiyasına görə də bağlayır.
    /// Bütün ev həqiqətən tutulubsa, Airbnb mərtəbələrin öz elanlarını da bağlayır.
    /// </remarks>
    public static IEnumerable<ClosedByPlatform> Closing(UnitId unit, IEnumerable<ClosedByPlatform> closures)
    {
        var sources = UnitHierarchy.Descendants(unit);
        return closures.Where(closure => closure.Unit == unit || sources.Contains(closure.Unit));
    }
}
