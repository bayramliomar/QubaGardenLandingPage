using System.Net;

namespace QubaGarden.Api;

/// <summary>Qonağın internet ünvanı. Sorğu bura Cloudflare və Vercel-dən keçib çatır, ünvan başlıqdan gəlir.</summary>
/// <remarks>Başlığı saxtalaşdırmaq olar: ona görə yalnız statistika və hədd üçündür, icazə üçün deyil.</remarks>
internal static class VisitorAddress
{
    public static string? Of(IHeaderDictionary headers)
    {
        var value = headers["CF-Connecting-IP"] is [{ } visitor] ? visitor : headers["X-Forwarded-For"].ToString().Split(',')[0];
        return IPAddress.TryParse(value.Trim(), out var address) ? address.ToString() : null;
    }
}
