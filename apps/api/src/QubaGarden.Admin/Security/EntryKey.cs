using System.Security.Cryptography;
using System.Text;

namespace QubaGarden.Admin.Security;

/// <summary>
/// Panelin gizli linki. Linki bilməyən üçün burada heç nə yoxdur: hər ünvan nginx-in adi 404 səhifəsini qaytarır, giriş səhifəsi də.
/// </summary>
/// <remarks>
/// Şifrə və Authenticator-un <b>əvəzi deyil</b>, onlardan əvvəlki qatdır. <c>/e/{açar}</c> bir dəfə açılır,
/// brauzer onu cookie-də yadda saxlayır. Açar dəyişəndə köhnə cookie-lər də keçmir.
/// </remarks>
internal static class EntryKey
{
    public const string Setting = "Admin:EntryKey";

    public const string CookieName = "__Host-qubagarden-entry";

    private const int MinLength = 32;

    private const string Prefix = "/e/";

    /// <summary>nginx-in öz səhifəsi ilə eynidir: burada panel olduğu bilinmir.</summary>
    private const string NotFoundPage =
        "<html>\r\n<head><title>404 Not Found</title></head>\r\n<body>\r\n<center><h1>404 Not Found</h1></center>\r\n"
        + "<hr><center>nginx</center>\r\n</body>\r\n</html>\r\n";

    /// <summary>Panelin səhifəsinə gizli açarla aparan ünvan. Açar yoxdursa (lokal) adi ünvandır.</summary>
    public static string PathTo(string? key, string page) =>
        string.IsNullOrEmpty(key) ? $"/{page}" : $"{Prefix}{key}/{page}";

    public static void UseEntryKey(this WebApplication app)
    {
        var key = app.Configuration[Setting];

        if (string.IsNullOrEmpty(key) && app.Environment.IsDevelopment())
        {
            return;
        }

        if (key is not { Length: >= MinLength })
        {
            throw new InvalidOperationException($"{Setting} təyin edilməyib və ya {MinLength} simvoldan qısadır.");
        }

        var expected = Hash(key);

        app.Use(async (context, next) =>
        {
            var path = context.Request.Path.Value ?? string.Empty;

            if (path.StartsWith(Prefix, StringComparison.Ordinal))
            {
                var parts = path[Prefix.Length..].Split('/', 2);
                if (Matches(parts[0], expected))
                {
                    context.Response.Cookies.Append(CookieName, key, new CookieOptions
                    {
                        HttpOnly = true,
                        Secure = true,
                        // Strict olsaydı, link mesajdan açılanda cookie yönləndirmədən sonra göndərilməzdi.
                        SameSite = SameSiteMode.Lax,
                        Path = "/",
                        MaxAge = TimeSpan.FromDays(365),
                    });
                    context.Response.Headers.CacheControl = "no-store";
                    context.Response.Headers["Referrer-Policy"] = "no-referrer";

                    // Yalnız iki səhifə: ünvandakı mətn yönləndirməyə düşmür. # hissəsini brauzer özü saxlayır.
                    context.Response.Redirect(parts is [_, "setup"] ? "/setup" : "/");
                    return;
                }
            }
            else if (context.Request.Cookies[CookieName] is { } cookie && Matches(cookie, expected))
            {
                await next(context).ConfigureAwait(false);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status404NotFound;
            context.Response.ContentType = "text/html";
            await context.Response.WriteAsync(NotFoundPage, context.RequestAborted).ConfigureAwait(false);
        });
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));

    private static bool Matches(string value, byte[] expected) => CryptographicOperations.FixedTimeEquals(Hash(value), expected);
}
